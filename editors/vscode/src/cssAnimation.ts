import { cssTypes, readValue, splitList } from './cssValue.ts';

/** One animation of the CSS animation property, as far as the editor needs it. CssAnimation.cs reads the same. */
export interface CssAnimation {
  name: string;
  /** In milliseconds. */
  duration: number;
  rounds: number;
}

/** The start of the steps of an animation in a theme. */
export const keyframesStart = '@keyframes';

/** The @keyframes of Tailwind's default theme. */
export const defaultKeyframes = ['spin', 'ping', 'pulse', 'bounce'];

const noColors: ReadonlyMap<string, string> = new Map();
const animationName = /^(?!(?:initial|inherit|unset|revert|revert-layer|default)$)(?:-?[a-z_][\w-]*|--[\w-]+|"[^"]+"|'[^']+')$/i;

/** Reads the value of the animation property, or gives undefined when a browser would ignore it. */
export function parseAnimations(text: string): CssAnimation[] | undefined {
  const animations = splitList(text, ',').map(parseOne);
  return animations.every((animation) => animation !== undefined) ? animations : undefined;
}

/** Whether a value of an app can only be an animation. One word is none, which also ends the search in the words of one. */
export const isAnimation = (text: string): boolean =>
  splitList(text, ' ').length > 1 && parseAnimations(text)?.every(({ name, duration }) => name !== 'none' && duration > 0) === true;

function parseOne(text: string): CssAnimation | undefined {
  const words = splitList(text.replace(/\s+/g, ' '), ' ').filter((word) => word !== '');
  const times: number[] = [];
  const found: Record<string, string> = {};

  // Each part can be there once, in any order.
  const take = (part: string, value: string) => {
    if (part in found) {
      return false;
    }

    found[part] = value;
    return true;
  };

  for (const word of words) {
    const value = readValue(word, noColors);
    const keyword = word.toLowerCase();

    if ((value.type & (cssTypes.time | cssTypes.negativeTime)) !== 0) {
      times.push(parseFloat(value.text) * (value.text.endsWith('ms') ? 1 : 1000));
    } else if (!(
      (value.type === cssTypes.easing && take('easing', word)) ||
      ((value.type === cssTypes.integer || value.type === cssTypes.fraction || keyword === 'infinite') && take('rounds', keyword)) ||
      (/^(?:normal|(?:alternate-)?reverse|alternate)$/.test(keyword) && take('direction', keyword)) ||
      (/^(?:none|forwards|backwards|both)$/.test(keyword) && take('fill', keyword)) ||
      (/^(?:running|paused)$/.test(keyword) && take('state', keyword)) ||
      (animationName.test(word) && take('name', word.replace(/^["']|["']$/g, '')))
    )) {
      return undefined;
    }
  }

  const [duration = 0] = times;
  return words.length === 0 || times.length > 2 || duration < 0 ? undefined
    : { name: found.name ?? 'none', duration, rounds: found.rounds === 'infinite' ? Infinity : Number(found.rounds ?? 1) };
}

const amount = '[+-]?(?:\\d+(?:\\.\\d+)?|\\.\\d+)';
const zero = '[+-]?0(?:\\.0+)?';
const length = `\\s*(?:${amount}(?:px|rem|%)|${zero})\\s*`;
const depth = `\\s*(?:${amount}(?:px|rem)|${zero})\\s*`;
const factor = `\\s*${amount}%?\\s*`;
const angle = `\\s*(?:${amount}(?:deg|g?rad|turn)|0)\\s*`;

/** The functions that the class transform-[...] knows, with the values that they can have. */
const transform = new RegExp(
  `^(?:none|(?:(?:translate\\(${length}(?:,${length})?|translate[xy]\\(${length}|translatez\\(${depth}|translate3d\\(${length},${length},${depth}|` +
  `scale\\(${factor}(?:,${factor})?|scale[xyz]\\(${factor}|scale3d\\(${factor},${factor},${factor}|` +
  `rotate[xyz]?\\(${angle}|rotate3d\\((?:\\s*${amount}\\s*,){3}${angle}|skew\\(${angle}(?:,${angle})?|skew[xy]\\(${angle}|` +
  `perspective\\((?:\\s*none\\s*|(?!\\s*-)${depth})|matrix\\((?:\\s*${amount}\\s*,){5}\\s*${amount}\\s*|matrix3d\\((?:\\s*${amount}\\s*,){15}\\s*${amount}\\s*)\\)\\s*)+)$`,
  'i');

/**
 * Finds the mistakes between the braces of @keyframes.
 * @param replaceVariables Puts the values in the place of the variables, or says what is wrong with them.
 */
export function checkKeyframes(
  body: string,
  replaceVariables: (text: string) => { text: string } | { problem: string },
  report: (message: string, start: number, length: number) => void): void {
  let position = 0;

  while (body.slice(position).trim() !== '') {
    const open = body.indexOf('{', position);

    if (open < 0) {
      reportPart('is not a step. A step looks like 50% { opacity: 0.5; }.', position, body.length);
      return;
    }

    const close = body.indexOf('}', open);
    const end = close < 0 ? body.length : close;

    for (const [from, to] of splitAt(',', position, open)) {
      const place = readValue(body.slice(from, to).trim().toLowerCase(), noColors);

      if (!/^(?:from|to)$/.test(place.text) && !(place.type === cssTypes.percentage && parseFloat(place.text) <= 100)) {
        reportPart('is not the place of a step. Use from, to or a percentage from 0% to 100%.', from, to);
      }
    }

    splitAt(';', open + 1, end).forEach(([from, to]) => checkDeclaration(from, to));
    position = end + 1;
  }

  function checkDeclaration(from: number, to: number): void {
    const text = body.slice(from, to);
    const colon = text.indexOf(':');

    if (text.trim() === '') {
      return;
    }

    if (colon < 0) {
      reportPart('has no colon between the name and the value.', from, to);
      return;
    }

    const property = text.slice(0, colon).trim().toLowerCase();

    if (!/^(?:opacity|transform|animation-timing-function)$/.test(property)) {
      reportPart('is not supported in @keyframes. Only opacity, transform and animation-timing-function are.', from, from + colon);
      return;
    }

    const replaced = replaceVariables(text.slice(colon + 1).trim().replace(/\s+/g, ' '));

    if ('problem' in replaced) {
      reportPart(`cannot be used: ${replaced.problem}.`, from + colon + 1, to);
      return;
    }

    const { type } = readValue(replaced.text, noColors);
    const numbers = cssTypes.integer | cssTypes.fraction | cssTypes.percentage | cssTypes.negativeInteger | cssTypes.negativeFraction | cssTypes.negativePercentage;
    const isValid = property === 'opacity' ? (type & numbers) !== 0
      : property === 'transform' ? transform.test(replaced.text)
      : type === cssTypes.easing;

    if (!isValid) {
      reportPart(`is not a value that ${property} can have here.`, from + colon + 1, to);
    }
  }

  // A comma or a semicolon between parentheses belongs to the value.
  function splitAt(separator: string, start: number, end: number): [number, number][] {
    const parts: [number, number][] = [];
    let parentheses = 0;
    let from = start;

    for (let index = start; index < end; index++) {
      parentheses += body[index] === '(' ? 1 : body[index] === ')' ? -1 : 0;

      if (body[index] === separator && parentheses === 0) {
        parts.push([from, index]);
        from = index + 1;
      }
    }

    return [...parts, [from, end]];
  }

  function reportPart(message: string, start: number, end: number): void {
    const text = body.slice(start, end);
    report(`'${text.trim()}' ${message}`, start + text.length - text.trimStart().length, text.trim().length);
  }
}
