/** The font size that stands for any other one where only the type of a value with em counts, and the one of a browser. */
export const usualFontSize = 16;

/** The size of 1vw that stands for any other one where only the type of a value counts. */
const usualPart = 10;

// Chrome has no length above this one.
const largestLength = 33554400;
const largestNumber = 2147483647;

/** What stands for the units that always have the same size. */
const units = new Map<string, [unit: string, factor: number]>([
  ['rem', ['px', usualFontSize]],
  ['in', ['px', 96]],
  ['cm', ['px', 96 / 2.54]],
  ['mm', ['px', 96 / 25.4]],
  ['q', ['px', 96 / 101.6]],
  ['pc', ['px', 16]],
  ['pt', ['px', 96 / 72]],
  ['turn', ['deg', 360]],
  ['grad', ['deg', 0.9]],
  ['rad', ['deg', 180 / Math.PI]],
  ['s', ['ms', 1000]],
]);

/**
 * A sum with one number for each unit, where px stands for all fixed lengths, deg for all angles and ms for all times. When it
 * is open, the result is not known, so that only the units count.
 */
interface Sum {
  terms: Map<string, number>;
  isOpen: boolean;
}

const names = 'calc|min|max|clamp';
const allNames = `${names}|round|mod|rem|sin|cos|tan|asin|acos|atan2?|pow|sqrt|hypot|log|exp|abs|sign`;
const allUnits = 'px|cm|mm|q|in|pc|pt|r?(?:em|ex|ch|ic|lh|cap)|[sld]?v(?:w|h|i|b|min|max)|cq(?:w|h|i|b|min|max)|deg|grad|rad|turn|m?s';
const plainNumber = '[+-]?(?:\\d+(?:\\.\\d+)?|\\.\\d+)(?:e[+-]?\\d+)?';

/** A string or an address, which stay as they are, the start of a calculation, or a length in a fixed unit. */
const partPattern = new RegExp(
  `"[^"]*"|'[^']*'|url\\([^)]*\\)|(?<![a-z\\d-])(?<start>(?:${names})\\()|(?<![a-z\\d#.+%-])(?<number>${plainNumber})(?<unit>cm|mm|q|in|pc|pt)(?![a-z\\d%-])`, 'gi');
const anyFunction = new RegExp(`(?<![a-z\\d-])(?:${allNames})\\(`, 'gi');
const functionName = new RegExp(`^(?:${allNames})$`);
const endOfNumber = /(?<![a-z\d-])[\d.]*\d(?:[a-z]+|%)$/i;
const numberPattern = new RegExp(`(?<number>${plainNumber})(?<unit>%|${allUnits})?(?![a-z\\d%.-])`, 'iy');
const constantPattern = /(?:pi|e|nan|-?infinity)(?![a-z\d(-])/iy;
const nonePattern = /none(?![a-z\d(-])/iy;
const functionPattern = new RegExp(`(?<name>${allNames})\\(`, 'iy');

const constants = new Map([['pi', Math.PI], ['e', Math.E], ['nan', NaN], ['infinity', Infinity], ['-infinity', -Infinity]]);

/** Whether foldMath has something to do in a text. */
export const needsMath = (text: string): boolean =>
  [...text.matchAll(partPattern)].some(({ groups }) => groups!.start !== undefined || groups!.unit !== undefined);

/** Whether a text is one calculation and nothing else. */
export function isWholeMath(text: string): boolean {
  const [match] = text.matchAll(partPattern);
  return match?.index === 0 && match.groups!.start !== undefined && findEnd(text, match[0].length - 1) === text.length;
}

/** Whether a text starts with a calculation. */
export const startsWithMath = (text: string): boolean => text.search(anyFunction) === 0;

/** The pixels that 1 of a unit stands for, or undefined when that is not known. */
type SizeOf = (unit: string) => number | undefined;

/** Sizes that stand for any other ones where only the type of a value counts. */
export const usualSizes = (hasPercentages: boolean): SizeOf => (unit) =>
  unit === 'em' ? usualFontSize
  : unit === '%' ? (hasPercentages ? usualPart : undefined)
  : /^(?:ex|ch|ic|cap|lh|[sld]?v.*|cq.*)$/.test(unit) ? usualPart
  : undefined;

/**
 * Whether a text has a calculation that is right in CSS, but that the library cannot do: one with a unit or a function that is
 * not supported, such as 1rlh or round(), or one with a percentage for a class that does not take it.
 */
export const isOpenMath = (text: string, hasPercentages = false): boolean => [...text.matchAll(anyFunction)].some((match) => {
  const end = findEnd(text, match.index + match[0].length - 1);
  const value = end < 0 ? undefined : evaluate(text.slice(match.index, end), usualSizes(hasPercentages));
  return value !== undefined && !isSingle(value);
});

/**
 * Writes the calculations of a class as CSS needs them. As in Tailwind, the spaces around the operators can be missing:
 * calc(1rem+2px) becomes calc(1rem_+_2px).
 */
export function addMathSpaces(text: string): string {
  if (text.search(anyFunction) < 0) {
    return text;
  }

  const isMath: boolean[] = [];
  let result = '';

  for (let index = 0; index < text.length; index++) {
    const current = text[index];

    if (current === '(') {
      // Parentheses without a name belong to the calculation around them.
      const name = /[a-z\d]*$/.exec(text.slice(0, index))![0];
      isMath.push(name === '' ? isMath.at(-1) === true : functionName.test(name));
    } else if (current === ')') {
      isMath.pop();
    } else if (/[+\-*/]/.test(current) && isMath.at(-1) === true && isOperator(text, index, result)) {
      result += `${isSpace(result.at(-1)) ? '' : '_'}${current}${isSpace(text[index + 1]) ? '' : '_'}`;
      continue;
    }

    result += current;
  }

  return result;
}

function isOperator(text: string, index: number, before: string): boolean {
  const trimmed = before.replace(/[\s_]+$/, '');
  const next = text[index + 1] ?? ' ';

  // The sign of a number, also of its exponent, and a dash in a name are no operators.
  if (/[+\-*/(,]$/.test(trimmed) || (/\de$/i.test(trimmed) && /\d/.test(next))) {
    return false;
  }

  return trimmed.length < before.length || /[\d)]$/.test(trimmed) || /[\d(+\-*/]/.test(next) || endOfNumber.test(before);
}

/** Replaces --spacing(4) by a calculation with the spacing unit of the theme, which is 4px or var(--spacing) here. */
export function replaceSpacing(text: string, unit: string, space: string): string {
  const name = '--spacing(';
  let result = text;

  for (let start = result.indexOf(name); start >= 0; start = result.indexOf(name, start + 1)) {
    const end = findEnd(result, start + name.length - 1);
    const content = end < 0 ? '' : result.slice(start + name.length, end - 1);

    // Tailwind takes exactly one number.
    if (/[^\s_]/.test(content) && !hasComma(content)) {
      result = `${result.slice(0, start)}calc(${unit}${space}*${space}${content})${result.slice(end)}`;
    }
  }

  return result;
}

function hasComma(text: string): boolean {
  let depth = 0;
  return [...text].some((character) => {
    depth += character === '(' ? 1 : character === ')' ? -1 : 0;
    return character === ',' && depth === 0;
  });
}

/**
 * Writes the result in the place of each calculation that has one, and pixels in the place of cm, mm, Q, in, pc and pt. The
 * sizes are those of 1em, 1% and so on in a calculation; a number is the font size alone. Without them, only calc(1em * 2) has a
 * result: 2em. The library does the same in CssMath.cs; class-list/math-cases.json tests both.
 */
export function foldMath(text: string, sizes?: number | SizeOf): string {
  const sizeOf: SizeOf = typeof sizes === 'function' ? sizes : (unit) => (unit === 'em' ? sizes : undefined);
  let result = '';
  let position = 0;

  for (const match of text.matchAll(partPattern)) {
    // A calculation in one that is already done.
    if (match.index < position) {
      continue;
    }

    result += text.slice(position, match.index);
    position = match.index + match[0].length;
    let part = match[0];

    if (match.groups!.unit !== undefined) {
      part = write('px', Number(match.groups!.number) * units.get(match.groups!.unit.toLowerCase())![1]);
    } else if (match.groups!.start !== undefined) {
      const end = findEnd(text, position - 1);

      if (end > 0) {
        part = text.slice(match.index, end);
        position = end;
        const value = evaluate(part, sizeOf);
        part = value !== undefined && isSingle(value) ? write(...[...value.terms][0]) : part;
      }
    }

    result += part;
  }

  return result + text.slice(position);
}

/** Writes a number without an exponent and with ten decimals at most. */
export function formatNumber(value: number): string {
  const text = value.toFixed(10).replace(/\.?0+$/, '');
  return text === '-0' ? '0' : text;
}

function write(unit: string, number: number): string {
  const largest = unit === 'px' ? largestLength : largestNumber;
  return formatNumber(Number.isNaN(number) ? 0 : Math.max(-largest, Math.min(largest, number))) + unit;
}

/** Finds the position after the parenthesis that closes the one at a position, or -1. */
function findEnd(text: string, open: number): number {
  let depth = 0;

  for (let index = open; index < text.length; index++) {
    depth += text[index] === '(' ? 1 : text[index] === ')' ? -1 : 0;

    if (depth === 0) {
      return index + 1;
    }
  }

  return -1;
}

const isSpace = (character: string | undefined) => character !== undefined && /[\s_]/.test(character);
const sumOf = (unit: string, number: number): Sum => ({ terms: new Map([[unit, number]]), isOpen: false });
const isSingle = ({ terms, isOpen }: Sum) => !isOpen && terms.size === 1;
const isNumber = ({ terms }: Sum) => terms.size === 1 && terms.has('');
const numberOf = ({ terms }: Sum) => [...terms.values()][0];
const unitOf = ({ terms }: Sum) => [...terms.keys()][0];

// Nobody knows here what an unsupported function gives.
const isFactor = (sum: Sum) => isNumber(sum) || sum.terms.size === 0;
const scale = (sum: Sum, factor: number): Sum => ({ ...sum, terms: new Map([...sum.terms].map(([unit, number]) => [unit, number * factor])) });

/** Adds two values, or gives undefined when CSS cannot add their types. A percentage can be a part of anything but a number. */
function add(left: Sum, right: Sum, sign = 1): Sum | undefined {
  const kinds = new Set([...left.terms.keys(), ...right.terms.keys()].map((unit) => (/^(?:%|deg|ms)?$/.test(unit) ? unit : 'length')));

  if (kinds.size > 2 || (kinds.size === 2 && (!kinds.has('%') || kinds.has('')))) {
    return undefined;
  }

  const terms = new Map(left.terms);
  right.terms.forEach((number, unit) => terms.set(unit, (terms.get(unit) ?? 0) + sign * number));
  return { terms, isOpen: left.isOpen || right.isOpen };
}

function multiply(left: Sum, right: Sum): Sum | undefined {
  const [factor, other] = isNumber(left) ? [left, right] : [right, left];
  return !isFactor(factor) ? undefined
    : factor.isOpen || other.isOpen ? { terms: other.terms, isOpen: true }
    : scale(other, numberOf(factor));
}

function divide(left: Sum, right: Sum): Sum | undefined {
  if (isFactor(right)) {
    return left.isOpen || right.isOpen ? { terms: left.terms, isOpen: true }
      : { ...left, terms: new Map([...left.terms].map(([unit, number]) => [unit, number / numberOf(right)])) };
  }

  // A length divided by a length is a number.
  return isNumber(left) || add(left, right) === undefined ? undefined
    : isSingle(left) && isSingle(right) && unitOf(left) === unitOf(right) ? sumOf('', numberOf(left) / numberOf(right))
    : { terms: new Map([['', 0]]), isOpen: true };
}

/** Calculates a function, or gives undefined when it is wrong in CSS. */
function evaluate(text: string, sizeOf: SizeOf): Sum | undefined {
  let position = 0;
  const result = readValue();
  return position === text.length ? result : undefined;

  function take(pattern: RegExp): RegExpExecArray | undefined {
    pattern.lastIndex = position;
    const match = pattern.exec(text) ?? undefined;
    position += match?.[0].length ?? 0;
    return match;
  }

  function takeCharacter(character: string): boolean {
    const isNext = text[position] === character;
    position += isNext ? 1 : 0;
    return isNext;
  }

  function skipSpaces(): void {
    take(/[\s_]*/y);
  }

  function readValue(): Sum | undefined {
    skipSpaces();

    if (takeCharacter('(')) {
      const inner = readSum();
      skipSpaces();
      return inner !== undefined && takeCharacter(')') ? inner : undefined;
    }

    const match = take(numberPattern);

    if (match !== undefined) {
      const unit = (match.groups!.unit ?? '').toLowerCase();
      const number = Number(match.groups!.number);
      const known = units.get(unit);
      const size = sizeOf(unit);
      return known !== undefined ? sumOf(known[0], number * known[1])
        : size !== undefined ? sumOf('px', number * size)
        : sumOf(unit, number);
    }

    const constant = take(constantPattern);

    if (constant !== undefined) {
      return sumOf('', constants.get(constant[0].toLowerCase())!);
    }

    const start = position;
    const found = take(functionPattern);
    return found === undefined ? undefined : readFunction(found.groups!.name.toLowerCase(), findEnd(text, start + found[0].length - 1));
  }

  function readFunction(name: string, end: number): Sum | undefined {
    if (!/^(?:calc|min|max|clamp)$/.test(name)) {
      // Right in CSS, but the result is not known here.
      position = Math.max(end, position);
      return end < 0 ? undefined : { terms: new Map(), isOpen: true };
    }

    const values: (Sum | undefined)[] = [];

    do {
      skipSpaces();

      if (name === 'clamp' && values.length !== 1 && take(nonePattern) !== undefined) {
        values.push(undefined);
      } else {
        const value = readSum();

        if (value === undefined) {
          return undefined;
        }

        values.push(value);
      }

      skipSpaces();
    } while (takeCharacter(','));

    if (!takeCharacter(')') || (name === 'calc' && values.length !== 1) || (name === 'clamp' && values.length !== 3)) {
      return undefined;
    }

    const known = values.filter((value) => value !== undefined);
    const all = known.slice(1).reduce<Sum | undefined>((sum, value) => (sum === undefined ? undefined : add(sum, value)), known[0]);

    if (all === undefined || known.length === 1) {
      return all;
    }

    if (all.isOpen || all.terms.size !== 1) {
      return { terms: all.terms, isOpen: true };
    }

    const numbers = known.map(numberOf);

    // As in CSS, the smallest value of clamp() wins over the largest one.
    return sumOf(unitOf(all), name === 'min' || (name === 'clamp' && values[0] === undefined) ? Math.min(...numbers)
      : name === 'max' || values[2] === undefined ? Math.max(...numbers)
      : Math.max(numbers[0], Math.min(numbers[1], numbers[2])));
  }

  function readSum(): Sum | undefined {
    let sum = readProduct();

    // CSS needs a space on both sides, because 1px -2px are two values.
    for (let match; sum !== undefined && (match = take(/[\s_]+([+-])(?=[\s_])/y)) !== undefined;) {
      const next = readProduct();
      sum = next === undefined ? undefined : add(sum, next, match[1] === '-' ? -1 : 1);
    }

    return sum;
  }

  function readProduct(): Sum | undefined {
    let product = readValue();

    for (let match; product !== undefined && (match = take(/[\s_]*([*/])/y)) !== undefined;) {
      const next = readValue();
      product = next === undefined ? undefined : match[1] === '*' ? multiply(product, next) : divide(product, next);
    }

    return product;
  }
}
