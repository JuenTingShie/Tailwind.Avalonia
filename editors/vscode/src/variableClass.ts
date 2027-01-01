import { indexOutsideBrackets } from './classContext.ts';
import { findClassLists, parseName, splitClasses } from './classSorter.ts';
import { addMathSpaces, foldMath, formatNumber, isOpenMath, isWholeMath, needsMath, replaceSpacing, startsWithMath, usualSizes } from './cssMath.ts';
import { cssTypes, describeValue, fitsShadow, readShadows, readValue, splitList, type CssValue } from './cssValue.ts';
import { parseColor } from './themeColor.ts';
import { findOpacity, namespacesOf, type ThemeProblem, type VariableSource } from './themeVariables.ts';

/** What the check of a value needs. */
type ValueSource = Pick<VariableSource, 'data' | 'colors'>;

/** What a class does with a variable: which values its CSS property takes. VariableUses.cs explains the fields. */
interface VariableUse {
  purpose: string;
  accepts: number;
  unsupported?: number;
  parts?: number;
  also?: string;
  min?: number;
  max?: number;
  isCalculated?: boolean;
  hasPercentages?: boolean;
  canBeEmpty?: boolean;
  gradient?: string;
  stops?: string;
  otherStops?: string;
  places?: number;
}

/** The "variables" of classes.json, written by tools/TwClass.ClassList. */
export interface VariableData {
  /** Tailwind's variables that an app cannot change yet: the name, the type and the text. */
  defaults: [name: string, type: number, text: string][];
  /** The classes that can have a minus sign in front. */
  negative: string[];
  /** By the start of the class without its last dash, and the hint after a colon where that makes a difference. */
  uses: Record<string, VariableUse>;
}

/** A class with a variable or a type hint, without variants and modifier. */
export interface VariableClass {
  root: string;
  isNegative: boolean;
  use: VariableUse;
  /** What stands in the brackets, without the type hint. */
  value: string;
  /** The name of the variable when it is the whole value. */
  variable: string | undefined;
}

/** What comes of a class with a variable. The problem says why, for all but the first two. */
export interface VariableVerdict {
  state: 'valid' | 'unsupported' | 'missing' | 'wrong';
  problem?: string;
}

/** What the modifier of a class is for. With nothing, the class can have one that changes nothing. */
type ModifierTarget = 'color' | 'shadow' | 'line height' | 'nothing' | undefined;

const valid: VariableVerdict = { state: 'valid' };
const unsupported: VariableVerdict = { state: 'unsupported' };

const reference = /var\((--[A-Za-z\d_\u0080-\uffff-]+)\)/g;
const wholeReference = /^var\((--[A-Za-z\d_\u0080-\uffff-]+)\)$/;

/** A type hint. The start of an address (avares://) is not one. */
const hintPattern = /^([a-z-]+):(?!\/\/)/;

const anyNumber = cssTypes.integer | cssTypes.fraction | cssTypes.negativeInteger | cssTypes.negativeFraction;
const positiveNumber = cssTypes.integer | cssTypes.fraction;
const anyLength = cssTypes.length | cssTypes.negativeLength;
const anyPercentage = cssTypes.percentage | cssTypes.negativePercentage;

/** The regular expressions of classes.json. */
const patterns = new Map<string, RegExp>();

/**
 * Finds the classes of every tw:Tw.Class in an AXAML file that cannot use their variable. The library decides the same in
 * VariableClass.cs, also for the build and for the Visual Studio extension; class-list/problem-results.json has its answers.
 */
export function findVariableProblems(theme: VariableSource, axaml: string): ThemeProblem[] {
  return findClassLists(axaml).flatMap(({ start: listStart, text }) =>
    splitClasses(text).flatMap(({ raw, start }) => {
      const { name, utility } = parseName(raw);
      const { state, problem } = checkVariables(theme, utility);

      // The theme may be in C#, so nobody knows here which variables there are. Only Tailwind's own have a known type.
      return problem === undefined || (state === 'missing' && !theme.isWritten)
        ? []
        : [{ message: `Tw.Class cannot use the variable in '${name}': ${problem}.`, start: listStart + start, length: raw.length }];
    }));
}

/** Writes the calculations of a class as in CSS: p-[--spacing(4)] becomes p-[calc(4px_*_4)]. */
function addSpaces(theme: VariableSource, utility: string): string {
  const unit = utility.includes('--spacing(') ? theme.find('--spacing') : '';
  return addMathSpaces(typeof unit === 'string' ? utility : replaceSpacing(utility, unit.text, '_'));
}

/** Says what is wrong with the variables of a class without variants. */
export function checkVariables(theme: VariableSource, written: string): VariableVerdict {
  const utility = addSpaces(theme, written);
  const slash = indexOutsideBrackets(utility, '/');

  if (slash < 0 && !utility.includes('--')) {
    return valid;
  }

  const name = slash < 0 ? utility : utility.slice(0, slash);
  const item = readVariableClass(theme.data, name);

  if (item === undefined) {
    return unsupported;
  }

  const verdict = item === 'plain' ? valid : checkValue(theme, item);

  if (slash < 0 || verdict.state === 'unsupported') {
    return verdict;
  }

  const target = item === 'plain' ? findModifierTarget(theme, name) : modifierTargetOf(item);

  // What stands in for a wrong value has no opacity, and the colors of a whole shadow from a variable do not change.
  if (verdict.problem !== undefined ? target !== 'line height' : target === 'nothing') {
    return verdict;
  }

  const text = utility.slice(slash + 1);
  const modifier = readVariable(text);

  if (modifier === undefined) {
    const opacity = verdict.problem === undefined && target === 'color' ? findOpacity((other) => theme.names.includes(other), text) : undefined;
    return opacity === undefined ? verdict : checkModifier(theme, target, opacity);
  }

  // Tailwind has no type hints in a modifier.
  if (modifier.hint !== '' || target === undefined) {
    return unsupported;
  }

  return verdict.problem === undefined ? checkModifier(theme, target, modifier.variable) : verdict;
}

/** Reads a class with a variable or a type hint. It is plain when it has neither, and undefined when it is another one. */
export function readVariableClass({ uses, negative }: VariableData, utility: string): VariableClass | 'plain' | undefined {
  const end = utility.search(/-[[(]/);

  if (end <= 0) {
    return 'plain';
  }

  const isNegative = utility.startsWith('-');
  const root = utility.slice(isNegative ? 1 : 0, end);
  const text = utility.slice(end + 1);
  const whole = readVariable(text);
  let hint = whole?.hint ?? '';
  let value = whole === undefined ? '' : `var(${whole.variable})`;

  if (whole === undefined) {
    if (!/^\[.+\]$/s.test(text)) {
      return undefined;
    }

    const content = text.slice(1, -1);
    const found = hintPattern.exec(content);
    hint = found?.[1] ?? '';
    value = content.slice(found?.[0].length ?? 0);

    if (found === null && !value.includes('var(')) {
      return 'plain';
    }

    // As in Tailwind, a value that does not start with a variable can say itself what it is for.
    if (hint === '' && !value.startsWith('var(')) {
      hint = value.startsWith('url(') || value.includes('gradient(') ? 'image'
        : startsWithNumber(value) ? 'length'
        // For a picture, Tailwind takes a calculation for a percentage first.
        : startsWithMath(value) ? (root === 'bg' || root === 'mask' ? 'percentage' : 'length')
        : '';
    }
  }

  const use = findUse(uses, root, hint);
  return use === undefined || (isNegative && !negative.includes(root)) ? undefined : { root, isNegative, use, value, variable: whole?.variable };
}

/** Reads (--name), (hint:--name) and the same in brackets with var(). */
export function readVariable(text: string): { hint: string; variable: string } | undefined {
  const [, open, content, close] = /^([[(])(.+)([\])])$/s.exec(text) ?? [];

  if (content === undefined || (open === '(') !== (close === ')')) {
    return undefined;
  }

  const found = hintPattern.exec(content);
  const rest = content.slice(found?.[0].length ?? 0);
  const variable = wholeReference.exec(open === '(' ? `var(${rest})` : rest)?.[1];
  return variable === undefined ? undefined : { hint: found?.[1] ?? '', variable };
}

/** The type hint at the start of a value. */
export const findHint = (value: string): string | undefined => hintPattern.exec(value)?.[1];

/** Says whether a modifier can have the value of a variable. */
export function checkModifier(theme: VariableSource, target: ModifierTarget, variable: string): VariableVerdict {
  const value = theme.find(variable);

  if (typeof value === 'string') {
    return { state: 'missing', problem: value };
  }

  const isValid = target === 'line height' ? takes(theme, theme.data.uses['leading'], value)
    : target === 'shadow' ? takes(theme, theme.data.uses['opacity'], value)
    // It has to be a percentage up to 100%. Tailwind writes the slash of a class into color-mix().
    : value.type === cssTypes.percentage && parseFloat(value.text) <= 100;

  if (isValid) {
    return valid;
  }

  const description = value.type === cssTypes.percentage ? value.text : describeValue(value);
  const advice = target === 'color' ? '. Use one from 0% to 100%' : '';
  return { state: 'wrong', problem: `'${variable}' is ${description}, which the ${target === 'line height' ? target : 'opacity'} cannot be${advice}` };
}

/** Says whether a class can have its value. */
export function checkValue(theme: VariableSource, item: VariableClass): VariableVerdict {
  if (item.variable !== undefined) {
    const value = theme.find(item.variable);
    return typeof value === 'string' ? { state: 'missing', problem: value } : checkVariable(theme, item, item.variable, value);
  }

  let problem: string | undefined;
  const text = item.value.replace(reference, (_, name: string) => {
    const value = theme.find(name);

    if (typeof value === 'string') {
      problem ??= value;
      return '';
    }

    return value.text.replaceAll(', ', ',').replaceAll(' ', '_');
  });

  // var(--name,red) is not supported, and neither is every calculation.
  if (text.includes('--') || isOpenMath(text, item.use.hasPercentages)) {
    return unsupported;
  }

  if (problem !== undefined) {
    return { state: 'missing', problem };
  }

  if (text === item.value) {
    // A browser ignores a class without a variable whose value is wrong.
    return fits(theme, item.use, text) ? valid : unsupported;
  }

  // Only the type counts, and the sizes do not change it.
  const css = foldMath(text.replaceAll('_', ' ').trim(), usualSizes(item.use.hasPercentages === true));

  if (isWholeMath(text)) {
    return takes(theme, item.use, readValue(text, theme.colors)) ? valid : { state: 'wrong', problem: `'${css}' is not a value that ${item.use.purpose} can have` };
  }

  const isStartOfGradient = item.use.gradient !== undefined && !css.includes(',') && matches(css, item.use.gradient);
  const value = readValue(css, theme.colors);

  if (!isStartOfGradient && isOtherList(theme, item.use, value)) {
    return unsupported;
  }

  return isStartOfGradient || takes(theme, item.use, value)
    ? valid
    : { state: 'wrong', problem: `'${css}' is not a value that ${item.use.purpose} can have` };
}

export function checkVariable({ data, colors }: ValueSource, { root, isNegative, use }: Pick<VariableClass, 'root' | 'isNegative' | 'use'>, variable: string, found: CssValue): VariableVerdict {
  if (isOpenMath(found.text, use.hasPercentages)) {
    return unsupported;
  }

  const other = use.unsupported ?? 0;
  const value = settle(use, found);

  // CSS calculates with the value then, which only works for a single number, and 0 is no length there.
  const isTaken = isNegative
    ? (value.type & use.accepts) !== 0 || (value.type & other & (anyLength | anyPercentage)) !== 0
    : takes({ data, colors }, use, value) || (value.type & other) !== 0;

  if (!isTaken) {
    const better = findBetterHint(data, root, value.type);
    const advice = better === undefined ? '' : `. Write ${root}-(${better.hint === '' ? '' : `${better.hint}:`}${variable}) for ${better.purpose}`;

    // Some take only whole numbers, or not every one.
    const description = (value.type & anyNumber) !== 0 && (use.accepts & anyNumber) !== 0 ? value.text : describeValue(value);
    return { state: 'wrong', problem: `'${variable}' is ${description}, which ${use.purpose} cannot be${advice}` };
  }

  if ((value.type & other) !== 0 || isOtherList({ data, colors }, use, value)) {
    return unsupported;
  }

  // For inset-shadow, Tailwind writes the word inset in front of the variable, which cannot be there twice.
  const shadows = value.type === cssTypes.shadow ? readShadows(value.text, colors) : undefined;
  const isOtherShadow = shadows !== undefined && (root === 'inset-shadow' ? shadows[0].isInset : !fitsShadow(root, shadows));

  return isOtherShadow ? { state: 'wrong', problem: `'${variable}' is a shadow of another kind, which cannot be used here` } : valid;
}

/** Whether the value is right in CSS. */
export const takes = (theme: ValueSource, use: VariableUse, value: CssValue): boolean => isSupported(theme, use, value) || isOtherList(theme, use, value);

/** Whether the value is a list of colors and places that is right in CSS, but not supported by the library. */
const isOtherList = (theme: ValueSource, use: VariableUse, value: CssValue): boolean =>
  use.otherStops !== undefined && !isSupported(theme, use, value) && matches(kindsOf(theme, use, value.text), use.otherStops);

/**
 * The value that CSS takes for the result of a calculation: the nearest whole number for an order, and 0 for a padding that
 * would be smaller. Any other value stays as it is.
 */
export function settle({ accepts, unsupported: other = 0, min = 0, max = Infinity }: VariableUse, value: CssValue): CssValue {
  if (value.isComputed !== true || needsMath(value.text)) {
    return value;
  }

  const types = accepts | other;

  if ((value.type & anyNumber) !== 0 && (types & anyNumber) !== 0) {
    let number = Number(value.text);
    number = (types & cssTypes.fraction) === 0 ? Math.floor(number + 0.5) : number;
    number = (types & cssTypes.negativeInteger) === 0 ? Math.min(Math.max(number, min), max) : number;
    return { ...readValue(formatNumber(number), new Map()), isComputed: true };
  }

  const [positive, smallest] = value.type === cssTypes.negativeLength ? [cssTypes.length, '0px']
    : value.type === cssTypes.negativePercentage ? [cssTypes.percentage, '0%']
    : value.type === cssTypes.negativeTime ? [cssTypes.time, '0s']
    : [0, ''];
  return (types & positive) !== 0 && (types & value.type) === 0 ? { type: positive, text: smallest, isComputed: true } : value;
}

function isSupported(theme: ValueSource, use: VariableUse, found: CssValue): boolean {
  const value = settle(use, found);

  if (value.text === '') {
    return use.canBeEmpty === true;
  }

  const parts = splitList(value.text, ' ');

  return takesPart(use, value) ||
    (parts.length > 1 && parts.length <= (use.parts ?? 1) &&
      parts.every((part) => takesPart(use, readValue(part, theme.colors)) || (use.also !== undefined && part !== 'none' && matches(part, use.also)))) ||
    (use.also !== undefined && matches(value.text, use.also)) ||
    (use.stops !== undefined && matches(kindsOf(theme, use, value.text), use.stops));
}

/**
 * Describes a list with a letter for each part: a, b or c for a color with none, one or two places, h for a place alone, p for
 * two of them, s for the start of a gradient, t for an angle that only is a start after the word from, and x for anything else.
 */
function kindsOf({ colors }: ValueSource, { gradient, places = 0 }: VariableUse, text: string): string {
  const isPlace = (word: string, types: number) =>
    (readValue(word, colors).type & types) !== 0 || /^(?:[+-]?0|(?:calc|min|max|clamp)\(.*\))$/i.test(word);

  return splitList(text, ',').map((part, index) => {
    const words = splitList(part, ' ');

    if (index === 0 && gradient !== undefined) {
      if (matches(part, gradient)) {
        return 's';
      }

      if (isPlace(words[0], cssTypes.angle) && (words.length === 1 || matches(words.slice(1).join(' '), gradient))) {
        return 't';
      }
    }

    const isColor = readValue(words[0], colors).type === cssTypes.color;
    const rest = isColor ? words.slice(1) : words;
    return rest.every((word) => isPlace(word, places)) ? (isColor ? 'abc' : 'xhp')[rest.length] ?? 'x' : 'x';
  }).join('');
}

function takesPart({ accepts, unsupported: other = 0, isCalculated, min = 0, max = Infinity }: VariableUse, { type, text, isComputed }: CssValue): boolean {
  if ((type & accepts) !== 0) {
    return (type & positiveNumber) === 0 || (Number(text) >= min && Number(text) <= max);
  }

  // Only 0 can be a length or an angle without a unit, but not as the result of a calculation.
  return !isCalculated && isComputed !== true && ((accepts | other) & (cssTypes.length | cssTypes.angle)) !== 0 && (type & positiveNumber) !== 0 && Number(text) === 0;
}

/** Whether a value can have one of the types, as far as the classes would confuse them without a type hint. */
function fits({ colors }: VariableSource, { accepts }: VariableUse, text: string): boolean {
  const isColor = parseColor(text.replaceAll('_', ' ').trim(), colors) !== undefined;

  return accepts === cssTypes.color ? isColor
    : accepts === cssTypes.fonts ? !isColor && !startsWithNumber(text)
    : accepts === positiveNumber ? startsWithNumber(text)
    : !isColor;
}

function modifierTargetOf({ root, use, variable }: VariableClass): ModifierTarget {
  return use.accepts === cssTypes.color ? 'color'
    : use.accepts === cssTypes.shadow ? (variable === undefined ? 'shadow' : 'nothing')
    : root === 'text' ? 'line height'
    : undefined;
}

/** Finds what the modifier of a class without a variable is for: text-lg, shadow-md, bg-red-500 or bg-[#0af]. */
function findModifierTarget(theme: VariableSource, utility: string): ModifierTarget {
  const { uses } = theme.data;
  const bracket = utility.indexOf('-[');
  const root = bracket > 0 ? utility.slice(0, bracket) : findRoot(uses, utility);

  if (root === undefined) {
    return undefined;
  }

  const name = utility.slice(root.length + 1);
  const value = bracket > 0 && name.endsWith(']') ? readValue(name.slice(1, -1).replaceAll('_', ' ').trim(), theme.colors) : undefined;
  const has = (hint: string, start: string) => {
    const use = findUse(uses, root, hint);
    return value === undefined ? typeof theme.find(start + name) !== 'string' : use !== undefined && takes(theme, use, value);
  };

  return root === 'text' && has('length', '--text-') ? 'line height'
    : findUse(uses, root, '')?.accepts === cssTypes.shadow && has('', `--${root}-`) ? 'shadow'
    : findUse(uses, root, 'color')?.accepts === cssTypes.color && (/^(?:transparent|current|inherit)$/.test(name) || namespacesOf(root).some(([prefix, hint]) => hint === 'color' && has(hint, prefix))) ? 'color'
    : undefined;
}

/** Finds the start of a class with a value without brackets: border-t for border-t-red-500. */
function findRoot(uses: VariableData['uses'], utility: string): string | undefined {
  for (let dash = utility.lastIndexOf('-'); dash > 0; dash = utility.lastIndexOf('-', dash - 1)) {
    if (Object.hasOwn(uses, utility.slice(0, dash))) {
      return utility.slice(0, dash);
    }
  }

  return undefined;
}

export function findUse(uses: VariableData['uses'], root: string, hint: string): VariableUse | undefined {
  const name = [`${root}:${hint}`, root].find((other) => Object.hasOwn(uses, other));
  return name === undefined ? undefined : uses[name];
}

/** The hint with which a class takes a value of this type, and what that is for. */
function findBetterHint({ uses }: VariableData, root: string, type: number): { hint: string; purpose: string } | undefined {
  for (const hint of ['', 'color', 'length', 'position', 'family-name']) {
    const name = hint === '' ? root : `${root}:${hint}`;

    if (Object.hasOwn(uses, name) && (uses[name].accepts & type) !== 0) {
      return { hint, purpose: uses[name].purpose };
    }
  }

  return undefined;
}

function matches(text: string, pattern: string): boolean {
  let expression = patterns.get(pattern);

  if (expression === undefined) {
    expression = new RegExp(`^(?:${pattern})$`, 'i');
    patterns.set(pattern, expression);
  }

  return expression.test(text);
}

const startsWithNumber = (text: string) => /^[+\-.]*\d/.test(text);
