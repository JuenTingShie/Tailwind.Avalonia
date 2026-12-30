import { indexOutsideBrackets } from './classContext.ts';
import { parseColor } from './themeColor.ts';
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
