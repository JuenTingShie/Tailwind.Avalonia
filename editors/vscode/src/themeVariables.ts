import type { ClassList } from './classList.ts';
import { cssTypes, formatNumber, readValue, type CssValue } from './cssValue.ts';
import { parseColor } from './themeColor.ts';
import type { VariableData } from './variableClass.ts';

/** A mistake in the text of a theme, and which part of the text it is about. */
export interface ThemeProblem {
  message: string;
  start: number;
  length: number;
}

/** The variables of a theme by name: a length in pixels, or a color as #rrggbb or #rrggbbaa. */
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

/** The namespaces that TwClass has. */
export const namespaces = ['--breakpoint-', '--color-', '--container-', '--spacing-'];

/** Tailwind's other variables, which have no effect yet. */
const unsupportedNamespaces = [
  '--font-', '--text-', '--tracking-', '--leading-', '--tab-size-', '--radius-', '--shadow-', '--inset-shadow-',
  '--drop-shadow-', '--text-shadow-', '--blur-', '--perspective-', '--zoom-', '--aspect-', '--ease-', '--animate-',
  '--default-',
];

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
  const references = new Map<string, { target: string; part: TextPart }>();

  // What an own variable is for is not known here, so its value is only checked where a class uses it.
  const own = new Map<string, { text: string; part: TextPart }>();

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

  for (const [name, { part }] of references) {
    const value = follow(name, part);

    if (value !== undefined) {
      values.set(name, value);
    }
  }

  // The classes only see what came of them.
  references.clear();
  const known = [...values.keys(), ...others.keys(), ...own.keys()];
  return { variables: values, source: { find, names: known, isWritten: css !== undefined, colors: names, data: list.variables }, problems };

  function find(name: string): CssValue | string {
    const value = values.get(name);

    if (value !== undefined) {
      return typeof value === 'string' ? { type: cssTypes.color, text: value } : { type: cssTypes.length, text: `${formatNumber(value)}px` };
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
    const target = referenceIn(value);

    if (name.endsWith('*')) {
      if (value !== 'initial') {
        report(`'${name}' only takes the value initial, not '${value}'.`, part);
        return;
      }

      // As in Tailwind, --spacing-* also takes --spacing away.
      const start = name === '--*' ? '--' : name.slice(0, -2);

      for (const variables of [values, references, own, others]) {
        [...variables.keys()].filter((key) => key.startsWith(start)).forEach((key) => variables.delete(key));
      }
    } else if (value === 'initial') {
      values.delete(name);
      references.delete(name);
      own.delete(name);
    } else if (isOwn(name)) {
      own.set(name, { text: value.replace(/\s*[\r\n]\s*/g, ' '), part });

      // CSS takes the next declaration for a part of the value.
      if (/--[A-Za-z\d_\u0080-\uffff-]+\s*:/.test(value)) {
        report(`'${name}' has no semicolon after its value.`, part);
      }
    } else if (target !== undefined) {
      references.set(name, { target, part });
    } else {
      const parsed = parseValue(name, value);

      if (parsed !== undefined) {
        values.set(name, parsed);
        references.delete(name);
      } else if (value.includes('--') && value.includes(':')) {
        report(`'${name}' has no semicolon after its value.`, part);
      } else {
        report(describeMistake(name, value), part);
      }
    }
  }

  function follow(name: string, part: TextPart): number | string | undefined {
    const visited = new Set([name]);
    let { target } = references.get(name)!;

    for (let next = findReference(target); next !== undefined; next = findReference(target)) {
      if (visited.has(target)) {
        report(`'${name}' refers to itself.`, part);
        return undefined;
      }

      visited.add(target);
      target = next;
    }

    if (own.has(target)) {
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
      report(`'${name}' refers to '${target}', which the theme does not have.`, part);
    } else if ((typeof value === 'string') !== isColor(name)) {
      report(`'${name}' refers to '${target}', which is ${typeof value === 'string' ? 'a color' : 'a length'}.`, part);
      return undefined;
    }

    return value;
  }

  function findReference(name: string): string | undefined {
    return references.get(name)?.target ?? referenceIn(own.get(name)?.text ?? '');
  }

  function parseValue(name: string, value: string): number | string | undefined {
    return isColor(name) ? parseColor(value, names) : parseLength(value);
  }

  /** The text of a variable, with the values in the place of the variables in it. */
  function expand(name: string, visited: string[]): { text: string } | { missing: string } | { isCircle: true } {
    if (visited.includes(name)) {
      return { isCircle: true };
    }

    const target = references.get(name)?.target;
    const value = values.get(name);
    const text = own.get(name)?.text ??
      (target !== undefined ? `var(${target})` : typeof value === 'number' ? `${formatNumber(value)}px` : value ?? others.get(name)?.text);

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
export const isOwn = (name: string) => name !== '--spacing' && !namespaces.some((start) => name.startsWith(start));

const describeMistake = (name: string, value: string) =>
  isColor(name) ? `'${value}' is not a color that '${name}' can have.` : `'${value}' is not a length that '${name}' can have. Use px or rem.`;

/** Tailwind's default theme. */
export function defaultsOf(list: ClassList): ThemeVariables {
  return new Map(list.theme.map(([name, , value]) => [name, isColor(name) ? value : Number(value)]));
}

function findMistakeInName(name: string): string | undefined {
  if (!name.startsWith('--')) {
    return `'${name}' does not start with '--'.`;
  }

  if (name === '--spacing' || name === '--*') {
    return undefined;
  }

  const namespace = namespaces.find((start) => name.startsWith(start));

  if (namespace !== undefined) {
    const rest = name.slice(namespace.length);
    return rest === '*' || variableName.test(rest.replace(/-\*$/, '')) ? undefined : `'${name}' is not a valid name.`;
  }

  if (unsupportedNamespaces.some((start) => name.startsWith(start))) {
    return `'${name}' is not supported yet.`;
  }

  return ownName.test(name) ? undefined : `'${name}' is not a valid name.`;
}

function parseLength(value: string): number | undefined {
  const [, number, unit] = /^(\d+|\d*\.\d+)(px|rem)$/i.exec(value) ?? (value === '0' ? [value, value, 'px'] : []);
  const pixels = Number(number) * (unit?.toLowerCase() === 'rem' ? 16 : 1);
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
