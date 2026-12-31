import { indexOutsideBrackets } from './classContext.ts';
import { parseColor } from './themeColor.ts';
import { findThemeClass, isIn, isOther, partsOf, type ThemeVariables } from './themeVariables.ts';
import { findHint } from './variableClass.ts';

/** What the order of the classes comes from. The files are the same for both extensions. */
export interface OrderData {
  /** The place of each pattern of class-order.txt. */
  places: ReadonlyMap<string, number>;
  /** The place and the kind of each variant of variant-order.json. */
  variants: ReadonlyMap<string, { place: number; kind: string }>;
  /** The CSS color names as #rrggbb. */
  colors: ReadonlyMap<string, string>;
  /** The CSS properties of the classes of each pattern, and of some single classes, of class-properties.json. */
  properties: ReadonlyMap<string, readonly string[]>;
}

export function readOrder(classOrder: string, variantOrder: [name: string, kind: string][], colors: [name: string, color: string][], classProperties: [properties: string, patterns: string][]): OrderData {
  const lines = classOrder.trimEnd().split(/\r?\n/);
  return {
    places: new Map(lines.flatMap((line, place) => line.split(' ').map((pattern): [string, number] => [pattern, place]))),
    variants: new Map(variantOrder.map(([name, kind], place) => [name, { place, kind }])),
    colors: new Map(colors),
    properties: new Map(classProperties.flatMap(([properties, patterns]) =>
      patterns.split(' ').map((pattern): [string, string[]] => [pattern, properties.split(' ')]))),
  };
}

/**
 * Finds the pattern in class-order.txt for a class without variants, or undefined when there is no such class. Its line is
 * the place in Tailwind's style sheet. The library does the same in Tw.ClassOrder.cs. editors/class-list/order.mjs explains
 * the patterns.
 */
export function findPattern({ places, colors }: OrderData, utility: string): string | undefined {
  const name = utility.replace(/^-/, '');
  const slash = indexOutsideBrackets(name, '/');
  const plain = name.slice(0, slash);

  return (slash > 0 ? (find(plain, '/') ?? find(plain, '')) : undefined) ?? find(name, '');

  function find(text: string, suffix: string): string | undefined {
    if (places.has(text + suffix)) {
      return text + suffix;
    }

    const variable = findVariable(text);
    const prefix = variable?.prefix ?? '';
    const found = variable?.kinds.find((kind) => places.has(prefix + kind + suffix));

    if (found !== undefined) {
      return prefix + found + suffix;
    }

    // Without a pattern of their own, the wider ones are for variables too.
    const bracket = variable === undefined ? text.indexOf('-[') : -1;
    let start = variable === undefined ? text : prefix.slice(0, -1);

    if (bracket > 0 && text.endsWith(']')) {
      const prefix = text.slice(0, bracket + 1);
      const pattern = [prefix + kindOf(text.slice(bracket + 2, -1)) + suffix, `${prefix}*${suffix}`].find((name) => places.has(name));

      if (pattern !== undefined) {
        return pattern;
      }

      start = text.slice(0, bracket);
    }

    for (let dash = start.lastIndexOf('-'); dash > 0; dash = start.lastIndexOf('-', dash - 1)) {
      const prefix = start.slice(0, dash + 1);
      const isNumber = /^\d/.test(start.slice(dash + 1));
      const pattern = [...(isNumber ? [`${prefix}0${suffix}`] : []), `${prefix}*${suffix}`].find((name) => places.has(name));

      if (pattern !== undefined) {
        return pattern;
      }
    }

    return undefined;
  }

  // bg-(--name), bg-[var(--name)] and both with a type hint, which decides the place.
  function findVariable(text: string): { prefix: string; kinds: string[] } | undefined {
    const place = text.indexOf('-(') > 0 ? text.indexOf('-(') : text.indexOf('-[');

    if (place <= 0 || !/[)\]]$/.test(text)) {
      return undefined;
    }

    const content = text.slice(place + 2, -1);
    const hint = findHint(content);
    const isVariable = text[place + 1] === '(' || content.startsWith('var(');
    return isVariable || hint !== undefined
      ? { prefix: text.slice(0, place + 1), kinds: [...(hint === undefined ? [] : [`(${hint})`]), '(*)', '*'] }
      : undefined;
  }

  function kindOf(value: string): string {
    if (parseColor(value.replaceAll('_', ' ').trim(), colors) !== undefined) {
      return '[#]';
    }

    return /^[+\-.]*\d/.test(value) ? '[0]' : '[*]';
  }
}

/** How many places there are for one line of class-order.txt: Tailwind puts classes with more properties first. */
export const placesPerLine = 8;

/** The place of every class that the file is about. */
export const usualPlace = 3;

/** Finds how Tailwind sorts a shadow of the theme, which can have the name of a color, and which CSS properties it sets. */
function findShadowOrder(theme: ThemeVariables, utility: string): { like: string; place: number; properties: string[] } | undefined {
  const slash = indexOutsideBrackets(utility, '/');
  const [, root, value] = /^((?:(?:inset|drop|text)-)?shadow)-([^[(]+)$/.exec(slash < 0 ? utility : utility.slice(0, slash)) ?? [];

  if (root === undefined || value === 'none' || value === 'inherit' || !theme.has(`--${root}-${value}`)) {
    return undefined;
  }

  const opacity = slash < 0 ? [] : [`--tw-${root}-alpha`];
  const properties = root === 'text-shadow' ? [...opacity, 'text-shadow']
    : root === 'drop-shadow' ? ['--tw-drop-shadow', ...opacity, '--tw-drop-shadow-size', 'filter']
    : [`--tw-${root}`, ...opacity, 'box-shadow'];

  // Without an opacity, Tailwind puts the shadows of a text at the place of their colors.
  return { like: slash >= 0 ? `${root}-sm/` : root === 'text-shadow' ? 'text-shadow-*' : `${root}-sm`, place: usualPlace, properties };
}

/**
 * Finds how Tailwind sorts a font, a font size or a shadow of the theme, and which CSS properties it sets: a class with the same first
 * property, and the place among those. For the first two, both follow from the variables that belong to it. The library does the same in
 * ThemeClass.cs.
 */
export function findThemeOrder(theme: ThemeVariables, utility: string): { like: string; place: number; properties?: string[] } | undefined {
  const slash = indexOutsideBrackets(utility, '/');
  const found = findThemeClass(theme, slash < 0 ? utility : utility.slice(0, slash), slash >= 0);

  if (found !== undefined && isOther(found.variable)) {
    const { root, variable, hint } = found;

    // A variable in parentheses with the same hint has the same place, but some without a hint have one of their own.
    const like = hint === 'color' ? `${root}-red-500${slash < 0 ? '' : '/50'}`
      : hint !== '' ? `${root}-(${hint}:${variable})`
      : root === 'cursor' ? `${root}-(${variable})`
      : `${root}-${variable}`;
    return { like, place: usualPlace };
  }

  const shadow = findShadowOrder(theme, utility);

  if (shadow !== undefined) {
    return shadow;
  }

  const size = findThemeClass(theme, slash < 0 ? utility : utility.slice(0, slash));

  if (size === undefined || !(isIn('--text-', size.variable) || isIn('--font-', size.variable))) {
    return undefined;
  }

  const { root, variable } = size;

  // As in Tailwind, the variables that belong to a size do not count with a line height after a slash.
  const parts = slash < 0 ? partsOf(theme, variable).map(({ suffix }) => suffix) : [];
  const properties = parts.map((part) => part.slice(2));

  if (root === 'font') {
    const place = usualPlace - (parts.includes('--font-feature-settings') ? 2 : 0) - (parts.includes('--font-variation-settings') ? 1 : 0);
    return { like: 'font-sans', place, properties: ['font-family', ...properties] };
  }

  if (slash >= 0) {
    return { like: 'text-sm', place: usualPlace, properties: ['font-size', 'line-height'] };
  }

  // The properties come in this order: the size, the line height, the weight and the letter spacing.
  const place = (parts.includes('--line-height') ? 0 : 4) + (parts.includes('--font-weight') ? 0 : 2) + (parts.includes('--letter-spacing') ? 0 : 1);
  return place === 7
    ? { like: 'text-[0]', place: usualPlace, properties: ['font-size'] }
    : { like: 'text-sm', place, properties: ['font-size', ...properties] };
}

/** Compares two classes in the same place as Tailwind does: numbers by their value, so that p-10 comes after p-4. */
export function compareNames(left: string, right: string): number {
  // Whole numbers are one part, everything else is a part for each character.
  const [ones, others] = [left, right].map((text) => text.match(/\d+|\D/g) ?? []);

  for (let index = 0; index < Math.min(ones.length, others.length); index++) {
    const [one, other] = [ones[index], others[index]];

    if (one !== other) {
      const areNumbers = /\d/.test(one) && /\d/.test(other);
      return (areNumbers ? Number(one) - Number(other) : 0) || (one < other ? -1 : 1);
    }
  }

  return ones.length - others.length;
}
