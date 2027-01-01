import type { ClassList } from './classList.ts';
import { checkKeyframes, defaultKeyframes, keyframesStart, parseAnimations } from './cssAnimation.ts';
import { foldMath, formatNumber, isOpenMath, isWholeMath, replaceSpacing, usualFontSize, usualSizes } from './cssMath.ts';
import { cssTypes, describeValue, fitsShadow, readShadows, readValue, type CssValue } from './cssValue.ts';
import { parseColor } from './themeColor.ts';
import { classNamespaces, otherClassNames, themeNamespaces, themeParts, type ThemeNamespace } from './themeNamespaces.ts';
import { findUse, settle, takes, type VariableData } from './variableClass.ts';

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

const lengthKind = 'a length';

/** No class takes these. VariableUses.cs has the same. */
const fontVariations = /^(?:normal|(?:(?:"[ -!#-~]{4}"|'[ -&(-~]{4}')\s+[+-]?(?:\d+(?:\.\d+)?|\.\d+)(?:\s*,\s*(?=\S)|$))+)$/i;

/** The variables that start like those of a namespace, but are for other classes in Tailwind. */
const otherNames = /^--(?:font-(?:weight|size)|text-(?:color|decoration-color|decoration-thickness|indent|shadow|underline-offset)|inset-(?:shadow|ring)|grid-(?:column|row)-(?:start|end))(?=-|$)/;

/** --text-shadow-md is not in --text-*, also when that is taken away. */
const isForOthers = (name: string, prefix: string) => /^--(?:text|font|inset|grid-column|grid-row)-$/.test(prefix) && name.startsWith(prefix) && otherNames.test(name);

function namespaceOf(name: string): ThemeNamespace | undefined {
  // --text-shadow-color-* starts like --text-shadow-*, so the longest one counts.
  const found = themeNamespaces
    .filter(({ prefix }) => (prefix.endsWith('-') ? name.startsWith(prefix) && !isForOthers(name, prefix) : name === prefix))
    .reduce<ThemeNamespace | undefined>((best, item) => (best === undefined || item.prefix.length > best.prefix.length ? item : best), undefined);
  const end = found?.prefix.endsWith('-') === true ? name.indexOf('--', found.prefix.length) : -1;
  return end < 0 ? found : (themeParts.find(({ prefix, suffix }) => prefix === found!.prefix && suffix === name.slice(end)) ?? found);
}

/** Whether two variables are for the same kind of value. The shadows only differ in what they can have. */
export const isSameKind = (name: string, other: string): boolean =>
  namespaceOf(name)?.kind === namespaceOf(other)?.kind || (isShadow(name) && isShadow(other));

/** Whether Tailwind's documentation does not list the namespace of a variable. */
export const isOther = (name: string): boolean => namespaceOf(name)?.isOther === true;

/** The variable of a class and what the class needs before one in parentheses to take it. */
export interface ThemeClass {
  root: string;
  variable: string;
  hint: string;
}

/**
 * Finds the variable of a class without modifier: --radius-card for rounded-card. The library does the same in ThemeClass.cs.
 * Before a slash, only colors and shadows count.
 */
export function findThemeClass(theme: ThemeVariables, name: string, isBeforeSlash = false): ThemeClass | undefined {
  if (/[[(]/.test(name)) {
    return undefined;
  }

  const width = isBeforeSlash ? undefined : findDefaultWidth(name);

  if (width !== undefined && theme.has(width)) {
    return { root: name, variable: width, hint: name.startsWith('divide') ? '' : 'length' };
  }

  const isNegative = name.startsWith('-');
  const plain = isNegative ? name.slice(1) : name;

  // As in Tailwind, the longest start counts: rounded-t-card is rounded-t with card.
  for (let dash = plain.lastIndexOf('-'); dash > 0; dash = plain.lastIndexOf('-', dash - 1)) {
    const [root, value] = [plain.slice(0, dash), plain.slice(dash + 1)];

    for (const [prefix, hint] of value === '' ? [] : namespacesOf(root)) {
      const isOfShadow = isShadow(prefix);

      if ((isBeforeSlash && !isOfShadow && hint !== 'color') || (isOfShadow ? isNegative || value === 'none' || value === 'inherit' : isOtherName(root, value))) {
        continue;
      }

      const variable = findName(theme, prefix, value);

      if (variable !== undefined) {
        return { root, variable, hint };
      }
    }
  }

  return undefined;
}

/** Finds the variable for what stands after the slash of a color: --opacity-half for bg-red-500/half. */
export const findOpacity = (has: (name: string) => boolean, modifier: string): string | undefined =>
  /[[(]/.test(modifier) ? undefined : [`--opacity-${modifier}`, `--opacity-${modifier.replaceAll('.', '_')}`].find(has);

/** The namespaces whose variables a class can have by name, with the hint for a variable in parentheses. */
export const namespacesOf = (root: string): readonly (readonly [prefix: string, hint: string])[] => (Object.hasOwn(classNamespaces, root) ? classNamespaces[root] : []);

/** Finds the variable with the width of a class that has none in its name. */
export const findDefaultWidth = (name: string): string | undefined =>
  name === 'ring' ? '--default-ring-width'
  : name === 'outline' ? '--default-outline-width'
  : /^(?:divide-[xy]|border(?:-(?:[xysetrbl]|b[se]))?)$/.test(name) ? '--default-border-width'
  : undefined;

/** As in Tailwind, a class with a dot can have a variable with an underscore, except for shadows. */
const findName = (theme: ThemeVariables, prefix: string, value: string) =>
  [prefix + value, ...(prefix.endsWith('shadow-') ? [] : [prefix + value.replaceAll('.', '_')])].find((name) => theme.has(name) && isIn(prefix, name));

/** Whether a name is another class, which counts before one of the theme: border-solid is no width. */
const isOtherName = (root: string, value: string) =>
  (/^(?:current|inherit|transparent)$/.test(value) && namespacesOf(root).some(([, hint]) => hint === 'color')) ||
  (Object.hasOwn(otherClassNames, root) && otherClassNames[root].includes(value));

/** Whether a class can have the name of a variable of this namespace. --text-sm--line-height belongs to another one. */
export function isIn(namespace: string, name: string): boolean {
  const found = namespaceOf(name);
  return found?.prefix === namespace && found.suffix === undefined;
}

/** The variables of a theme that belong to a font size or a font, and what each one is for. */
export function partsOf(theme: ThemeVariables, variable: string): { suffix: string; root: string | undefined; value: number | string }[] {
  const prefix = namespaceOf(variable)?.prefix;
  return themeParts
    .filter((part) => part.prefix === prefix && theme.has(variable + part.suffix!))
    .map(({ suffix, root }) => ({ suffix: suffix!, root, value: theme.get(variable + suffix!)! }));
}

const variableName = /^(?!.*--)[A-Za-z\d_-]+$/;

/** A name that Tailwind has no classes for, such as --my-color, or the start of several ones for --my-*. */
const ownName = /^--[A-Za-z\d_\u0080-\uffff-]+(?:(?<=-)\*)?$/;
const reference = /var\(\s*(--[A-Za-z\d_\u0080-\uffff-]+)\s*\)/g;

/** Whether a variable is for a box-shadow, a text-shadow or a drop-shadow(). */
export const isShadow = (name: string): boolean => /^--(?:(?:inset|drop|text)-)?shadow-$/.test(namespaceOf(name)?.prefix ?? '');

/** A length of a shadow that the classes take in brackets. */
const knownSize = /^-?(?:\d+(?:\.\d+)?|\.\d+)(?:(?<=^-?[0.]+)|px|r?em|ex|ch|ic|cap|lh|[sld]?v(?:w|h|i|b|min|max)|cq(?:w|h|i|b|min|max))$/i;
export const isColor = (name: string): boolean => namespaceOf(name)?.kind === 'a color';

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

  // Where the values of the animations are, whose @keyframes can come later.
  const animations = new Map<string, TextPart>();
  const blocks: TextPart[] = [];

  for (const declaration of splitDeclarations(css ?? '', report)) {
    if (isKeyframes(declaration.text)) {
      blocks.push(declaration);
      continue;
    }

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
      wrong.set(name, { text: expandSpacing(part.text), part });
    } else {
      values.set(name, value);
    }
  }

  const keyframes = new Set(defaultKeyframes);
  blocks.forEach(readKeyframes);

  for (const [name, part] of animations) {
    const value = wrong.has(name) ? undefined : values.get(name);
    const missing = value === undefined ? undefined : parseAnimations(String(value))?.find((animation) => animation.name !== 'none' && !keyframes.has(animation.name));

    if (missing !== undefined) {
      report(`'${name}' needs '${keyframesStart} ${missing.name}', which the theme does not have.`, part);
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
      // The library has other fonts for the lists of the default theme, so it knows them.
      const isFonts = typeof value === 'string' && list.theme.some(([other, , text]) => text === value && isIn('--font-', other));
      return isFonts ? { type: cssTypes.fonts, text: value } : typeOf(name, toCssValue(value, names));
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

  function readKeyframes({ text, start }: TextPart): void {
    const open = text.indexOf('{');
    const name = trimPart(text.slice(keyframesStart.length, open < 0 ? undefined : open), start + keyframesStart.length);
    const place = name.text === '' ? { text: text.slice(0, keyframesStart.length), start } : name;
    const isClosed = text.split('{').length === text.split('}').length;

    if (open < 0 || !isClosed) {
      report(`'${keyframesStart} ${name.text}' has no ${open < 0 ? "steps between '{' and '}'" : "'}' at its end"}.`, place);
    }

    if (open < 0) {
      return;
    }

    const [animation, ...others] = parseAnimations(name.text) ?? [];

    if (animation === undefined || others.length > 0 || animation.duration !== 0 || animation.rounds !== 1 || animation.name === 'none') {
      report(name.text === '' ? `'${keyframesStart}' has no name.` : `'${name.text}' is not a valid name for '${keyframesStart}'.`, place);
      return;
    }

    keyframes.add(animation.name);
    checkKeyframes(text.slice(open + 1, isClosed ? -1 : undefined), replaceVariables, (message, from, length) =>
      problems.push({ message, start: start + open + 1 + from, length }));
  }

  function replaceVariables(text: string): { text: string } | { problem: string } {
    let problem = '';
    const result = expandSpacing(text).replace(reference, (_, name: string) => {
      const expanded = expand(name, []);

      if ('text' in expanded) {
        return expanded.text;
      }

      problem = 'isCircle' in expanded ? `'${name}' refers to itself`
        : expanded.missing === name ? `the theme has no '${name}'`
        : `'${name}' refers to '${expanded.missing}', which the theme does not have`;
      return '';
    });

    return problem === '' ? { text: foldMath(result) } : { problem };
  }

  function declare(name: string, part: TextPart): void {
    const value = expandSpacing(part.text);

    if (name.startsWith('--animate-')) {
      animations.set(name, part);
    }

    if (name.endsWith('*')) {
      if (value !== 'initial') {
        report(`'${name}' only takes the value initial, not '${value}'.`, part);
        return;
      }

      // As in Tailwind, --spacing-* also takes --spacing away.
      const start = name === '--*' ? '--' : name.slice(0, -2);

      for (const variables of [values, references, own, wrong, others]) {
        [...variables.keys()].filter((key) => key.startsWith(start) && !isForOthers(key, `${start}-`)).forEach((key) => variables.delete(key));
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

    const css = typeOf(target, toCssValue(value, names));

    const parsed = parseValue(name, css.text);

    if (parsed === undefined) {
      // Two shadows can be of another kind.
      report(`'${name}' refers to '${target}', ${css.type === cssTypes.shadow && isShadow(name) ? `and ${describeMistake(name, css.text)}` : `which is ${describeValue(css)}.`}`, part);
      return undefined;
    }

    return typeof parsed === 'number' ? value : parsed;
  }

  function findReference(name: string): string | undefined {
    return references.get(name)?.target ?? referenceIn(own.get(name)?.text ?? '');
  }

  function describeMistake(name: string, value: string): string {
    const { kind, root, hint } = namespaceOf(name)!;
    const shadows = isShadow(name) ? readShadows(value, names) : undefined;
    const use = root === undefined ? undefined : findUse(list.variables.uses, root, hint ?? '');
    const sizes = cssTypes.length | cssTypes.negativeLength | cssTypes.integer | cssTypes.fraction;
    const isNumber = use !== undefined && (use.accepts & cssTypes.length) !== 0 && (readValue(value, names).type & sizes) !== 0;
    const isUnit = isNumber || kind === lengthKind || (shadows !== undefined && fitsShadow(root, shadows));
    return `'${value}' is not ${kind} that '${name}' can have.${isUnit ? ' Use px or rem.' : ''}`;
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
    const text = own.get(name)?.text ?? expandSpacing(references.get(name)?.part.text) ?? wrong.get(name)?.text ??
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

/** As in Tailwind, --spacing(4) is four times the variable, which the theme can still change. */
function expandSpacing<Text extends string | undefined>(text: Text): Text {
  return (text === undefined ? text : replaceSpacing(text, 'var(--spacing)', ' ')) as Text;
}

/** The variable that is the whole value. */
function referenceIn(value: string): string | undefined {
  const [match] = value.matchAll(reference);
  return match?.[0] === value ? match[1] : undefined;
}

/** Whether a name is one that Tailwind has no classes for. */
export const isOwn = (name: string) => namespaceOf(name) === undefined;

/** What a variable of the theme is. A time or a name alone is an animation there too. */
export const typeOf = (name: string, value: CssValue): CssValue => (isIn('--animate-', name) ? { ...value, type: cssTypes.animation } : value);

/** What a class gets for a variable of the theme. */
export const toCssValue = (value: number | string, colors: ReadonlyMap<string, string>): CssValue =>
  typeof value === 'number' ? { type: cssTypes.length, text: `${formatNumber(value)}px` } : readValue(value, colors);

/** Reads a value that a variable can have, or gives undefined when its classes cannot have it. */
export function parseThemeValue({ variables: data }: ClassList, colors: ReadonlyMap<string, string>, name: string, value: string): number | string | undefined {
  const { kind, root, hint, suffix } = namespaceOf(name)!;

  if (isColor(name)) {
    return parseColor(value, colors) ?? (value.toLowerCase() === 'currentcolor' ? value : undefined);
  }

  const use = root === undefined ? undefined : findUse(data.uses, root, hint ?? '');

  // Tailwind calculates with these, and the result is only a length when it has a unit.
  if (value === '0' && (name === '--spacing' || (use?.isCalculated === true && (use.accepts & cssTypes.length) !== 0))) {
    return undefined;
  }

  if (isShadow(name)) {
    const text = foldMath(value).replace(/\s+/g, ' ');
    // Only the types count, and the sizes do not change them.
    const shadows = readShadows(foldMath(text, usualSizes(false)), colors);
    return name.startsWith('--text-') && text.toLowerCase() === 'none' ? 'none'
      : shadows !== undefined && fitsShadow(root, shadows) && shadows.every(({ lengths }) => lengths.every((length) => knownSize.test(length))) ? text
      : undefined;
  }

  // Any word can be the name of @keyframes.
  if (root === 'animate') {
    const text = foldMath(value);
    return parseAnimations(text) === undefined ? undefined : text.replace(/\s+/g, ' ');
  }

  const found = readValue(root === undefined ? foldMath(value, usualFontSize) : value, colors);
  const css = use === undefined ? found : settle(use, found);
  const pixels = kind === lengthKind && !(css.isComputed === true && css.text === '0') ? parseLength(css.text, root === undefined) : undefined;

  if (pixels !== undefined) {
    return pixels;
  }

  if (suffix === '--font-variation-settings') {
    return fontVariations.test(css.text) ? css.text : undefined;
  }

  const isRight = use !== undefined && takes({ data, colors }, use, css) && !isOpenMath(css.text, use.hasPercentages);
  const isLength = (css.type & (cssTypes.length | cssTypes.negativeLength)) !== 0;
  return isRight && (!isLength || /\d(?:px|r?em|ex|ch|ic|cap|lh|[sld]?v(?:w|h|i|b|min|max)|cq(?:w|h|i|b|min|max))$/i.test(css.text) || isWholeMath(css.text)) && ((kind !== lengthKind && kind !== 'a size') || !css.text.includes(' ') || isWholeMath(css.text)) ? css.text : undefined;
}

/** Tailwind's default theme. */
export function defaultsOf(list: ClassList): ThemeVariables {
  // Some lengths depend on the font size, such as 0.025em.
  return new Map(list.theme.map(([name, , value]) => [name, namespaceOf(name)!.kind === lengthKind && !Number.isNaN(Number(value)) ? Number(value) : value]));
}

function findMistakeInName(name: string): string | undefined {
  if (!name.startsWith('--')) {
    return `'${name}' does not start with '--'.`;
  }

  if (name === '--*') {
    return undefined;
  }

  const { prefix: namespace, suffix = '' } = namespaceOf(name) ?? {};

  // These take away the default values of transition, ring, border and outline.
  if (namespace === undefined && name.startsWith('--default-') && !/^--default-(?:(?:transition|ring|border|outline)-)?\*$/.test(name)) {
    return /^--default-(?:mono-)?font-/.test(name) ? `'${name}' is not supported. Set the font on the window instead.` : `'${name}' is not supported.`;
  }

  if (namespace !== undefined) {
    const rest = name.slice(namespace.length, name.length - suffix.length);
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

const isKeyframes = (text: string) => /^@keyframes(?![a-z\d])/i.test(text);

function splitDeclarations(css: string, report: (message: string, part: TextPart) => void): TextPart[] {
  // Spaces keep everything after a comment in its place.
  const text = css.replace(/\/\*(?:.*?\*\/|.*$)/gs, (comment, start: number) => {
    if (!/^\/\*.*\*\/$/s.test(comment)) {
      report('A comment has no end.', { text: '/*', start });
    }

    return ' '.repeat(comment.length);
  });

  // A semicolon in a string or an address does not end the value.
  const plain = text.replace(/"[^"]*"|'[^']*'|url\([^)]*\)/gi, (literal) => ' '.repeat(literal.length));
  const parts: TextPart[] = [];

  for (let position = 0; position < text.length;) {
    const start = position + plain.slice(position).search(/\S|$/);
    let end: number;

    if (isKeyframes(plain.slice(start))) {
      end = findEndOfBlock(plain, start);
      position = end;
    } else {
      const semicolon = plain.indexOf(';', position);
      const next = plain.toLowerCase().indexOf(keyframesStart, position);
      const isWithoutSemicolon = next >= 0 && (semicolon < 0 || next < semicolon);
      end = isWithoutSemicolon ? next : semicolon < 0 ? text.length : semicolon;
      position = isWithoutSemicolon ? end : end + 1;
    }

    parts.push(trimPart(text.slice(Math.min(start, end), end), Math.min(start, end)));
  }

  return parts.filter((part) => part.text !== '');
}

/** Finds where @keyframes ends: after its last brace, or without one at the next semicolon. */
function findEndOfBlock(text: string, start: number): number {
  const open = text.indexOf('{', start);
  const semicolon = text.indexOf(';', start);

  if (open < 0 || (semicolon >= 0 && semicolon < open)) {
    return semicolon < 0 ? text.length : semicolon;
  }

  let depth = 0;

  for (let index = open; index < text.length; index++) {
    depth += text[index] === '{' ? 1 : text[index] === '}' ? -1 : 0;

    if (depth === 0) {
      return index + 1;
    }
  }

  return text.length;
}

/** Leaves out the white space around a part that starts at a position. */
function trimPart(text: string, start: number): TextPart {
  return { text: text.trim(), start: start + text.length - text.trimStart().length };
}
