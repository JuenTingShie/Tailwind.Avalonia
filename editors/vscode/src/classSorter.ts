import { compareNames, findPattern, findThemeOrder, placesPerLine, usualPlace, type OrderData } from './classOrder.ts';
import { splitVariants } from './classContext.ts';
import type { ThemeVariables } from './themeVariables.ts';
import { compareVariantKeys, parseVariant, toVariantKey, type Variant } from './variantOrder.ts';

export interface SortOptions {
  /** Longer lists get a line for each variant. Never when it is 0. */
  maxLength: number;
  /** One level of indentation, such as four spaces. */
  indent: string;
  lineBreak: string;
}

/** A part of the file to replace. */
export interface TextChange {
  start: number;
  length: number;
  text: string;
}

/** A class of a tw:Tw.Class. */
export interface ParsedClass {
  /** The class as it is written in the file, with entities such as &amp;. */
  raw: string;
  name: string;
  /** The variants as they are written, with their colons. */
  prefix: string;
  /** The name without its variants and the important modifier. */
  utility: string;
  isImportant: boolean;
  /** The pattern of class-order.txt and its place, or undefined for a class that Tailwind does not know. */
  pattern: string | undefined;
  place: number | undefined;
  /** The CSS properties that the class sets. */
  properties: readonly string[];
  variants: Variant[];
}

const attribute = /\s+([^\s=<>"'/]+)\s*=\s*(?:"([^"<]*)"|'([^'<]*)')/y;
const tagsAndComments = /<!--.*?(?:-->|$)|<!\[CDATA\[.*?(?:\]\]>|$)|<\?.*?(?:\?>|$)|<[^\s<>/!?"'=]+/gs;
const spaces = /(?:\s|&#(?:0*(?:9|10|13|32)|x0*(?:9|a|d|20));)+/i;

/**
 * Sorts the classes of every tw:Tw.Class in an AXAML file, or of those that touch a range. Leaves out bindings, and
 * attributes that are fine already.
 */
export function sortClassLists(data: OrderData, theme: ThemeVariables, axaml: string, options: SortOptions, range?: { start: number; end: number }): TextChange[] {
  return findClassLists(axaml)
    .filter(({ start, text }) => range === undefined || (start <= range.end && start + text.length >= range.start))
    .map(({ start, text, attributeStart }) => {
      const lines = sortClasses(data, theme, splitClasses(text).map(({ raw }) => raw));
      const single = lines.join(' ');

      if (options.maxLength === 0 || single.length <= options.maxLength || lines.length < 2) {
        return { start, length: text.length, text: single };
      }

      const lineStart = Math.max(axaml.lastIndexOf('\n', attributeStart), axaml.lastIndexOf('\r', attributeStart)) + 1;
      const separator = options.lineBreak + /^[ \t]*/.exec(axaml.slice(lineStart, attributeStart))![0] + options.indent;
      return { start, length: text.length, text: lines.map((line) => separator + line).join('') };
    })
    .filter(({ start, length, text }) => axaml.slice(start, start + length) !== text);
}

/**
 * Sorts classes as the Prettier plugin of Tailwind does. The first line has the classes without a variant, and each
 * variant has a line of its own after it.
 */
export function sortClasses(data: OrderData, theme: ThemeVariables, classes: string[]): string[] {
  const parsed = classes.map((raw) => parseClass(data, theme, raw));

  // Classes that Tailwind does not know, and marks such as group, come first and stay as they were.
  const unknown = parsed.filter(({ place }) => place === undefined);
  const sorted = parsed
    .filter(({ place }) => place !== undefined)
    .sort((left, right) => compareVariantKeys(left.variants, right.variants) || comparePlaces(left, right))
    .filter(({ name }, index, all) => index === 0 || name !== all[index - 1].name);

  const lines: string[][] = [unknown.map(({ raw }) => raw)];

  sorted.forEach(({ raw, variants }, index) => {
    if (compareVariantKeys(variants, sorted[index - 1]?.variants ?? []) !== 0) {
      lines.push([]);
    }

    lines.at(-1)!.push(raw);
  });

  return lines.filter((line) => line.length > 0).map((line) => line.join(' '));
}

/** Takes a class apart. The last part has the important modifier, which the utility has not. */
export function parseName(raw: string): { name: string; names: string[]; last: string; utility: string } {
  const name = decode(raw);
  const names = splitVariants(name);
  const last = names.pop()!;
  return { name, names, last, utility: last.replace(/(?<=.)!$/, '') };
}

export function parseClass(data: OrderData, theme: ThemeVariables, raw: string): ParsedClass {
  const { name, names, last, utility } = parseName(raw);
  const known = names.map((variant) => parseVariant(data, theme, variant)).filter((variant) => variant !== undefined);

  // The theme decides what a font or a font size sets, and which names are shadows or widths. That decides their place.
  const order = known.length === names.length ? findThemeOrder(theme, utility) : undefined;
  const pattern = known.length === names.length ? findPattern(data, utility) ?? (order === undefined ? undefined : findPattern(data, order.like)) : undefined;
  const like = order === undefined || pattern === undefined ? pattern : findPattern(data, order.like) ?? order.like;
  const line = like === undefined ? undefined : data.places.get(like);

  return {
    raw,
    name,
    prefix: name.slice(0, name.length - last.length),
    utility,
    isImportant: utility !== last,
    pattern,
    place: line === undefined ? undefined : line * placesPerLine + (order?.place ?? usualPlace),
    properties: order?.properties ?? (order === undefined ? data.properties.get(utility) : undefined) ?? data.properties.get(like ?? '') ?? [],
    variants: toVariantKey(known),
  };
}

/** Compares two known classes with the same variants. The later one wins when both set the same. */
export function comparePlaces(left: ParsedClass, right: ParsedClass): number {
  return left.place! - right.place! || compareNames(left.name, right.name);
}

/** Splits the text of a tw:Tw.Class into its classes and where each one starts in it. */
export function splitClasses(text: string): { raw: string; start: number }[] {
  let position = 0;

  return text
    .split(spaces)
    .filter((raw) => raw !== '')
    .map((raw) => {
      const start = text.indexOf(raw, position);
      position = start + raw.length;
      return { raw, start };
    });
}

/** Finds the text of each tw:Tw.Class in the tags of an AXAML file. */
export function findClassLists(axaml: string): { start: number; text: string; attributeStart: number }[] {
  const found = [];

  for (const { 0: match, index } of axaml.matchAll(tagsAndComments)) {
    if (/^<[!?]/.test(match)) {
      continue;
    }

    attribute.lastIndex = index + match.length;

    // A tag that is not finished ends the search in it.
    for (let next = attribute.exec(axaml); next !== null; next = attribute.exec(axaml)) {
      const [whole, name, double, single] = next;
      const text = double ?? single;

      if (/^[^:]+:Tw\.Class$/.test(name) && text.trim() !== '' && !text.trimStart().startsWith('{')) {
        const end = next.index + whole.length - 1;
        found.push({ start: end - text.length, text, attributeStart: next.index + whole.indexOf(name) });
      }
    }
  }

  return found;
}

function decode(text: string): string {
  const names: Record<string, string> = { amp: '&', lt: '<', gt: '>', quot: '"', apos: "'" };
  return text.replace(/&(amp|lt|gt|quot|apos);/g, (_, name: string) => names[name]);
}
