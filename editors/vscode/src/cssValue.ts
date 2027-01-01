import { isAnimation } from './cssAnimation.ts';
import { foldMath, formatNumber, isWholeMath, needsMath, usualSizes } from './cssMath.ts';
import { parseColor } from './themeColor.ts';

/** The types of the values, as in CssValue.cs. classes.json has the same numbers. */
export const cssTypes = {
  color: 1 << 0,
  length: 1 << 1,
  negativeLength: 1 << 2,
  integer: 1 << 3,
  fraction: 1 << 4,
  time: 1 << 5,
  shadow: 1 << 6,
  easing: 1 << 7,
  fonts: 1 << 8,
  ratio: 1 << 9,
  animation: 1 << 10,
  percentage: 1 << 11,
  negativePercentage: 1 << 12,
  negativeInteger: 1 << 13,
  negativeFraction: 1 << 14,
  negativeTime: 1 << 15,
  angle: 1 << 16,
  other: 1 << 17,
};

/** The value of a theme variable. */
export interface CssValue {
  type: number;
  text: string;
  /** Whether it is the result of a calculation. Where CSS does not take it, CSS then takes the nearest one instead. */
  isComputed?: boolean;
}

const descriptions = new Map([
  [cssTypes.color, 'a color'],
  [cssTypes.length, 'a length'],
  [cssTypes.negativeLength, 'a negative length'],
  [cssTypes.integer, 'a number'],
  [cssTypes.fraction, 'a number'],
  [cssTypes.time, 'a time'],
  [cssTypes.easing, 'an easing'],
  [cssTypes.fonts, 'a list of fonts'],
  [cssTypes.ratio, 'a ratio'],
  [cssTypes.animation, 'an animation'],
  [cssTypes.percentage, 'a percentage'],
  [cssTypes.negativePercentage, 'a negative percentage'],
  [cssTypes.negativeInteger, 'a negative number'],
  [cssTypes.negativeFraction, 'a negative number'],
  [cssTypes.negativeTime, 'a negative time'],
  [cssTypes.angle, 'an angle'],
]);

const lengthUnit = '[a-z]*(?:px|em|ex|ch|ic|lh|vw|vh|vi|vb|vmin|vmax|cap)|cm|mm|q|in|pt|pc|cq(?:w|h|i|b|min|max)';
const size = `[+-]?(?:(?:\\d+(?:\\.\\d+)?|\\.\\d+)(?:${lengthUnit})|0+(?:\\.0+)?|\\.0+)`;
const number = new RegExp(`^([+-]?(?:\\d+(?:\\.\\d+)?|\\.\\d+)(e[+-]?\\d+)?)(%|deg|grad|rad|turn|m?s|${lengthUnit})?$`, 'i');
const ratio = /^\d*\.?\d+\s*\/\s*\d*\.?\d+$/;
const easing = /^(?:linear|ease|ease-in|ease-out|ease-in-out|step-start|step-end|(?:cubic-bezier|steps|linear)\(.*\))$/i;
const shadowSize = new RegExp(`^${size}$`, 'i');

/** The value of a class with a minus sign in front. Two minus signs cancel each other out. */
export const negate = (text: string): string => (isWholeMath(text) ? `calc(${text} * -1)` : text.startsWith('-') ? text.slice(1) : `-${text}`);

/**
 * Finds the type of a value that an app wrote, and calculates it. A calculation with em, a percentage or a part of the window
 * stays, because their size is not known here.
 */
export function readValue(text: string, colors: ReadonlyMap<string, string>): CssValue {
  if (!needsMath(text)) {
    return findType(text, colors);
  }

  const folded = foldMath(text);
  const value = findType(folded, colors);

  if (value.type === cssTypes.other && needsMath(folded)) {
    const { type } = findType(foldMath(folded, usualSizes(true)), colors);
    value.type = type === cssTypes.negativeLength ? cssTypes.length : type;
  }

  return isWholeMath(text) ? { ...value, isComputed: true } : value;
}

function findType(text: string, colors: ReadonlyMap<string, string>): CssValue {
  const match = number.exec(text);

  if (match === null) {
    const isColor = parseColor(text, colors) !== undefined || text.toLowerCase() === 'currentcolor';
    const type = isColor ? cssTypes.color
      : easing.test(text) ? cssTypes.easing
      : ratio.test(text) ? cssTypes.ratio
      : readShadows(text, colors) !== undefined ? cssTypes.shadow
      : isAnimation(text) ? cssTypes.animation
      : cssTypes.other;
    return { type, text };
  }

  const [, digits, exponent] = match;
  const unit = (match[3] ?? '').toLowerCase();
  const isNegative = text.startsWith('-');
  const pick = (positive: number, negative: number) => (isNegative ? negative : positive);
  const isWhole = !digits.includes('.') && exponent === undefined;
  const type = unit === '' ? (isWhole ? pick(cssTypes.integer, cssTypes.negativeInteger) : pick(cssTypes.fraction, cssTypes.negativeFraction))
    : unit === '%' ? pick(cssTypes.percentage, cssTypes.negativePercentage)
    : /^(?:deg|grad|rad|turn)$/.test(unit) ? cssTypes.angle
    : /^m?s$/.test(unit) ? pick(cssTypes.time, cssTypes.negativeTime)
    : pick(cssTypes.length, cssTypes.negativeLength);
  return { type, text: (exponent === undefined ? digits.replace(/^\+/, '') : formatNumber(Number(digits))) + unit };
}

/** What a value is, for messages. */
export function describeValue({ type, text }: CssValue): string {
  // Lengths alone can be many other things too.
  if (type === cssTypes.shadow && (/[#(]/.test(text) || splitList(text, ' ').some((part) => /^[a-z]/i.test(part)))) {
    return 'a shadow';
  }

  return descriptions.get(type) ?? (text === '' ? 'empty' : `'${text}'`);
}

/** Splits a list, but not between parentheses. */
export function splitList(text: string, separator: string): string[] {
  const parts: string[] = [];
  let depth = 0;
  let start = 0;

  for (let index = 0; index < text.length; index++) {
    depth += text[index] === '(' ? 1 : text[index] === ')' ? -1 : 0;

    if (text[index] === separator && depth === 0) {
      parts.push(text.slice(start, index).trim());
      start = index + 1;
    }
  }

  return [...parts, text.slice(start).trim()];
}

/** One shadow of a list. */
export interface Shadow {
  isInset: boolean;
  lengths: string[];
}

/**
 * Finds the lengths of each shadow in a list and whether it is inside, or gives undefined when the text is something else. As
 * in CSS, the color and the word inset can come before or after the lengths.
 */
export function readShadows(text: string, colors: ReadonlyMap<string, string>): Shadow[] | undefined {
  const shadows: Shadow[] = [];

  for (const shadow of splitList(text, ',')) {
    const words = splitList(shadow, ' ').filter((word) => word !== '');
    const start = Math.max(0, words.findIndex((word) => shadowSize.test(word)));
    const rest = words.slice(start);
    const end = rest.findIndex((word) => !shadowSize.test(word));
    const lengths = end < 0 ? rest : rest.slice(0, end);
    const others = [...words.slice(0, start), ...rest.slice(lengths.length)];
    const known = others.filter((word) => word.toLowerCase() !== 'inset');
    const insets = others.length - known.length;

    if (lengths.length < 2 || lengths.length > 4 || lengths[2]?.startsWith('-') || insets > 1 || known.length > 1 ||
      known.some((word) => readValue(word, colors).type !== cssTypes.color)) {
      return undefined;
    }

    shadows.push({ isInset: insets === 1, lengths });
  }

  return shadows;
}

/**
 * Whether the shadows of a class can be these: those of a text and a filter have no spread and are not inside, and Tailwind
 * makes one filter of a variable.
 */
export const fitsShadow = (root: string | undefined, shadows: Shadow[]): boolean =>
  (root !== 'text-shadow' && root !== 'drop-shadow') ||
  (shadows.every(({ isInset, lengths }) => !isInset && lengths.length < 4) && (root === 'text-shadow' || shadows.length === 1));
