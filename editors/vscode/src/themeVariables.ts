import type { ClassList } from './classList.ts';
import { cssTypes, describeValue, formatNumber, readValue, type CssValue } from './cssValue.ts';
import { parseColor } from './themeColor.ts';
import { takes, type VariableData } from './variableClass.ts';

/** A mistake in the text of a theme, and which part of the text it is about. */
export interface ThemeProblem {
  message: string;
  start: number;
  length: number;
}

/**
 * The variables of a theme by name, without those whose value is wrong: a length in pixels, a color as #rrggbb or #rrggbbaa,
 * or else what CSS writes.
 */
export type ThemeVariables = ReadonlyMap<string, number | string>;

/** What a class with a variable needs from the theme. */
export interface VariableSource {
  /** The value of a variable, or what is wrong with it. */
  find: (name: string) => CssValue | string;
  /** Every variable of the theme, in no particular order. */
  names: string[];
  /** Whether there is a tw:Tw.Theme with text. If not, the theme can be in C#. */
  isWritten: boolean;
  /** The CSS color names as #rrggbb. */
  colors: ReadonlyMap<string, string>;
  data: VariableData;
}

interface TextPart {
  text: string;
  start: number;
}

/** The variables with one start, or one variable. ThemeNamespace.cs has the same table and explains the fields. */
interface ThemeNamespace {
  prefix: string;
  kind: string;
  root?: string;
}

const lengthKind = 'a length';

const themeNamespaces: ThemeNamespace[] = [
  { prefix: '--spacing', kind: lengthKind, root: 'translate' },
  { prefix: '--breakpoint-', kind: lengthKind },
  { prefix: '--color-', kind: 'a color', root: 'bg' },
  { prefix: '--container-', kind: lengthKind, root: 'w' },
  { prefix: '--spacing-', kind: lengthKind, root: 'm' },
  { prefix: '--radius-', kind: lengthKind, root: 'rounded' },
  { prefix: '--blur-', kind: lengthKind, root: 'blur' },
  { prefix: '--perspective-', kind: lengthKind, root: 'perspective' },
  { prefix: '--aspect-', kind: 'a ratio', root: 'aspect' },
  { prefix: '--ease-', kind: 'an easing', root: 'ease' },
  { prefix: '--default-transition-duration', kind: 'a time', root: 'duration' },
  { prefix: '--default-transition-timing-function', kind: 'an easing', root: 'ease' },
];

/** The namespaces that TwClass has. */
export const namespaces = themeNamespaces.map(({ prefix }) => prefix).filter((prefix) => prefix.endsWith('-'));

/** Tailwind's other variables, which an app cannot change yet. */
const unsupportedNamespaces = [
  '--font-', '--text-', '--tracking-', '--leading-', '--shadow-', '--inset-shadow-', '--drop-shadow-', '--text-shadow-', '--animate-',
  '--default-',
];

const namespaceOf = (name: string) => themeNamespaces.find(({ prefix }) => (prefix.endsWith('-') ? name.startsWith(prefix) : name === prefix));

const variableName = /^(?!.*--)[A-Za-z\d_-]+$/;

/** A name that Tailwind has no classes for, such as --my-color, or the start of several ones for --my-*. */
const ownName = /^--[A-Za-z\d_\u0080-\uffff-]+(?:(?<=-)\*)?$/;
const reference = /var\(\s*(--[A-Za-z\d_\u0080-\uffff-]+)\s*\)/g;
const isColor = (name: string) => name.startsWith('--color-');

/**
 * Reads the text of Tw.Theme on top of Tailwind's default theme. The library does the same in ThemeVariables.cs, and
 * class-list/theme-results.json has what it says for each theme in theme-cases.json.
 */
export function parseTheme(list: ClassList, css: string | undefined): { variables: ThemeVariables; source: VariableSource; problems: ThemeProblem[] } {
  // Tailwind's variables that an app can only take away, all at once.
  const others = new Map(list.variables.defaults.map(([name, type, text]): [string, CssValue] => [name, { type, text }]));
  const values = new Map(defaultsOf(list));
  const names = new Map(list.colors);
  const problems: ThemeProblem[] = [];
  const report = (message: string, { text, start }: TextPart) => problems.push({ message, start, length: text.length });

  // References are looked up at the end, so that they see the last value of a variable.
  const references = new Map<string, { target: string | undefined; part: TextPart }>();

  // What an own variable is for is not known here, so its value is only checked where a class uses it.
  const own = new Map<string, { text: string; part: TextPart }>();

  // Values that the classes of the variable cannot have. As in CSS, the variable still has them.
  const wrong = new Map<string, { text: string; part: TextPart }>();

  for (const declaration of splitDeclarations(css ?? '', report)) {
    const colon = declaration.text.indexOf(':');

    if (colon < 0) {
      report(`'${declaration.text}' has no colon between the name and the value.`, declaration);
      continue;
    }

    const name = trimPart(declaration.text.slice(0, colon), declaration.start);
    const mistake = findMistakeInName(name.text);

    if (mistake !== undefined) {
      report(mistake, name);
    } else {
      declare(name.text, trimPart(declaration.text.slice(colon + 1), declaration.start + colon + 1));
    }
  }

  for (const [name, { part }] of own) {
    if ('isCircle' in expand(name, [])) {
      report(`'${name}' refers to itself.`, part);
    }
  }

  for (const [name, value] of [...references].map(([name, { part }]) => [name, follow(name, part)] as const)) {
    if (value === undefined) {
      const { part } = references.get(name)!;
      wrong.set(name, { text: part.text, part });
    } else {
      values.set(name, value);
    }
  }

  // The classes only see what came of them.
  references.clear();

  for (const [name, { text, part }] of wrong) {
    values.delete(name);
    own.set(name, { text: text.replace(/\s*[\r\n]\s*/g, ' '), part });
  }

  wrong.clear();
  const known = [...values.keys(), ...others.keys(), ...own.keys()];
  return { variables: values, source: { find, names: known, isWritten: css !== undefined, colors: names, data: list.variables }, problems };

  function find(name: string): CssValue | string {
    const value = values.get(name);

    if (value !== undefined) {
      return toCssValue(value, names);
    }

    const known = others.get(name);

    if (known !== undefined) {
      return known;
    }

    const expanded = expand(name, []);

    return 'text' in expanded ? readValue(expanded.text, names)
      : 'isCircle' in expanded ? `'${name}' refers to itself`
      : expanded.missing === name ? `the theme has no '${name}'`
      : `'${name}' refers to '${expanded.missing}', which the theme does not have`;
  }

  function declare(name: string, part: TextPart): void {
    const value = part.text;

    if (name.endsWith('*')) {
      if (value !== 'initial') {
        report(`'${name}' only takes the value initial, not '${value}'.`, part);
        return;
      }

      // As in Tailwind, --spacing-* also takes --spacing away.
      const start = name === '--*' ? '--' : name.slice(0, -2);

      for (const variables of [values, references, own, wrong, others]) {
        [...variables.keys()].filter((key) => key.startsWith(start)).forEach((key) => variables.delete(key));
      }
    } else if (value === 'initial') {
      values.delete(name);
      references.delete(name);
      own.delete(name);
      wrong.delete(name);
    } else if (isOwn(name)) {
      own.set(name, { text: value.replace(/\s*[\r\n]\s*/g, ' '), part });

      // CSS takes the next declaration for a part of the value.
      if (/--[A-Za-z\d_\u0080-\uffff-]+\s*:/.test(value)) {
        report(`'${name}' has no semicolon after its value.`, part);
      }
    } else if (value.search(reference) >= 0) {
      // Without a target, the variable is only a part of the value.
      references.set(name, { target: referenceIn(value), part });
      wrong.delete(name);
    } else {
      const parsed = parseValue(name, value);

      if (parsed !== undefined) {
        values.set(name, parsed);
        references.delete(name);
        wrong.delete(name);
      } else {
        report(value.includes('--') && value.includes(':') ? `'${name}' has no semicolon after its value.` : describeMistake(name, value), part);
        wrong.set(name, { text: value, part });
        references.delete(name);
      }
    }
  }

  function follow(name: string, part: TextPart): number | string | undefined {
    const visited = new Set([name]);
    let { target } = references.get(name)!;

    if (target === undefined) {
      const expanded = expand(name, []);

      if (!('text' in expanded)) {
        report('missing' in expanded ? `'${name}' refers to '${expanded.missing}', which the theme does not have.` : `'${name}' refers to itself.`, part);
        return undefined;
      }

      const parsed = parseValue(name, expanded.text);

      if (parsed === undefined) {
        report(describeMistake(name, expanded.text), part);
      }

      return parsed;
    }

    for (let next = findReference(target); next !== undefined; next = findReference(target)) {
      if (visited.has(target)) {
        report(`'${name}' refers to itself.`, part);
        return undefined;
      }

      visited.add(target);
      target = next;
    }

    const mistake = wrong.get(target);

    if (mistake !== undefined) {
      // The mistake is already reported.
      return parseValue(name, mistake.text);
    }

    if (own.has(target) || references.has(target)) {
      const expanded = expand(target, [name]);

      if ('text' in expanded) {
        const parsed = parseValue(name, expanded.text);

        if (parsed === undefined) {
          report(`'${name}' refers to '${target}', and ${describeMistake(name, expanded.text)}`, part);
        }

        return parsed;
      }

      report('missing' in expanded ? `'${name}' refers to '${expanded.missing}', which the theme does not have.` : `'${name}' refers to itself.`, part);
      return undefined;
    }

    const value = values.get(target);

    if (value === undefined) {
      report(others.has(target)
        ? `'${name}' refers to '${target}', which is ${describeValue(others.get(target)!)}.`
        : `'${name}' refers to '${target}', which the theme does not have.`, part);
      return undefined;
    }

    const css = toCssValue(value, names);

    if (parseValue(name, css.text) === undefined) {
      report(`'${name}' refers to '${target}', which is ${describeValue(css)}.`, part);
      return undefined;
    }

    return typeof value === 'number' ? value : parseValue(name, css.text);
  }

  function findReference(name: string): string | undefined {
    return references.get(name)?.target ?? referenceIn(own.get(name)?.text ?? '');
  }

  function parseValue(name: string, value: string): number | string | undefined {
    return parseThemeValue(list, names, name, value);
  }

  /** The text of a variable, with the values in the place of the variables in it. */
  function expand(name: string, visited: string[]): { text: string } | { missing: string } | { isCircle: true } {
    if (visited.includes(name)) {
      return { isCircle: true };
    }

    const value = values.get(name);
    const text = own.get(name)?.text ?? references.get(name)?.part.text ?? wrong.get(name)?.text ??
      (value === undefined ? others.get(name)?.text : toCssValue(value, names).text);

    if (text === undefined) {
      return { missing: name };
    }

    let result = '';
    let position = 0;

    for (const match of text.matchAll(reference)) {
      const part = expand(match[1], [...visited, name]);

      if (!('text' in part)) {
        return part;
      }

      result += text.slice(position, match.index) + part.text;
      position = match.index + match[0].length;
    }

    return { text: result + text.slice(position) };
  }
}

/** The variable that is the whole value. */
function referenceIn(value: string): string | undefined {
  const [match] = value.matchAll(reference);
  return match?.[0] === value ? match[1] : undefined;
}

/** Whether a name is one that Tailwind has no classes for. */
export const isOwn = (name: string) => namespaceOf(name) === undefined;

function describeMistake(name: string, value: string): string {
  const { kind } = namespaceOf(name)!;
  return `'${value}' is not ${kind} that '${name}' can have.${kind === lengthKind ? ' Use px or rem.' : ''}`;
}

/** What a class gets for a variable of the theme. */
export const toCssValue = (value: number | string, colors: ReadonlyMap<string, string>): CssValue =>
  typeof value === 'number' ? { type: cssTypes.length, text: `${formatNumber(value)}px` } : readValue(value, colors);

/** Reads a value that a variable can have, or gives undefined when its classes cannot have it. */
export function parseThemeValue({ variables: data }: ClassList, colors: ReadonlyMap<string, string>, name: string, value: string): number | string | undefined {
  const { kind, root } = namespaceOf(name)!;

  if (isColor(name)) {
    return parseColor(value, colors) ?? (value.toLowerCase() === 'currentcolor' ? value : undefined);
  }

  // Tailwind multiplies --spacing, and the result is only a length when it has a unit.
  if (name === '--spacing' && value === '0') {
    return undefined;
  }

  const css = readValue(value, colors);
  const pixels = kind === lengthKind ? parseLength(css.text, root === undefined) : undefined;

  if (pixels !== undefined) {
    return pixels;
  }

  const isRight = root !== undefined && takes({ data, colors }, data.uses[root], css);
  const isLength = (css.type & (cssTypes.length | cssTypes.negativeLength)) !== 0;
  return isRight && (kind !== lengthKind || ((!isLength || /\d(?:px|r?em)$/i.test(css.text)) && !css.text.includes(' '))) ? css.text : undefined;
}

/** Tailwind's default theme. */
export function defaultsOf(list: ClassList): ThemeVariables {
  return new Map(list.theme.map(([name, , value]) => [name, namespaceOf(name)!.kind === lengthKind ? Number(value) : value]));
}

function findMistakeInName(name: string): string | undefined {
  if (!name.startsWith('--')) {
    return `'${name}' does not start with '--'.`;
  }

  if (name === '--*') {
    return undefined;
  }

  const namespace = namespaceOf(name)?.prefix;

  // These two take away the default values of transition.
  if (namespace === undefined && !/^--default-(?:transition-)?\*$/.test(name) && unsupportedNamespaces.some((start) => name.startsWith(start))) {
    return `'${name}' is not supported yet.`;
  }

  if (namespace !== undefined) {
    const rest = name.slice(namespace.length);
    return rest === '*' || name === namespace && !namespace.endsWith('-') || variableName.test(rest.replace(/-\*$/, '')) ? undefined : `'${name}' is not a valid name.`;
  }

  return ownName.test(name) ? undefined : `'${name}' is not a valid name.`;
}

/** Parses a length that is the same everywhere. The em of a breakpoint is the font size that the user chose, like rem. */
function parseLength(value: string, isBreakpoint: boolean): number | undefined {
  const [, number, unit] = /^(\d+|\d*\.\d+)(px|r?em)$/i.exec(value) ?? (value === '0' ? [value, value, 'px'] : []);

  if (unit?.toLowerCase() === 'em' && !isBreakpoint) {
    return undefined;
  }

  const pixels = Number(number) * (unit?.toLowerCase() === 'px' ? 1 : 16);
  return Number.isFinite(pixels) ? pixels : undefined;
}

function splitDeclarations(css: string, report: (message: string, part: TextPart) => void): TextPart[] {
  // Spaces keep everything after a comment in its place.
  const text = css.replace(/\/\*(?:.*?\*\/|.*$)/gs, (comment, start: number) => {
    if (!/^\/\*.*\*\/$/s.test(comment)) {
      report('A comment has no end.', { text: '/*', start });
    }

    return ' '.repeat(comment.length);
  });

  let position = 0;

  // A semicolon in a string or an address does not end the value.
  return text
    .replace(/"[^"]*"|'[^']*'|url\([^)]*\)/gi, (literal) => ' '.repeat(literal.length))
    .split(';')
    .map((part) => {
      const start = position;
      position += part.length + 1;
      return trimPart(text.slice(start, start + part.length), start);
    })
    .filter((part) => part.text !== '');
}

/** Leaves out the white space around a part that starts at a position. */
function trimPart(text: string, start: number): TextPart {
  return { text: text.trim(), start: start + text.length - text.trimStart().length };
}
