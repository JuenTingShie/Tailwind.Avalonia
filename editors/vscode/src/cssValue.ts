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
const shadow = new RegExp(`^(?:inset\\s+)?${size}(?:\\s+${size}){1,3}(\\s+\\S.*)?$`, 'i');

/** Finds the type of a value that an app wrote. */
export function readValue(text: string, colors: ReadonlyMap<string, string>): CssValue {
  const match = number.exec(text);

  if (match === null) {
    const isColor = parseColor(text, colors) !== undefined || text.toLowerCase() === 'currentcolor';
    const type = isColor ? cssTypes.color
      : easing.test(text) ? cssTypes.easing
      : ratio.test(text) ? cssTypes.ratio
      : isShadow(text, colors) ? cssTypes.shadow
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

/** Writes a number without an exponent and with ten decimals at most. */
export function formatNumber(value: number): string {
  return value.toFixed(10).replace(/\.?0+$/, '');
}

function isShadow(text: string, colors: ReadonlyMap<string, string>): boolean {
  return splitList(text, ',').every((part) => {
    const match = shadow.exec(part);
    const color = match?.[1]?.trim() ?? '';
    return match !== null && (color === '' || readValue(color, colors).type === cssTypes.color);
  });
}
