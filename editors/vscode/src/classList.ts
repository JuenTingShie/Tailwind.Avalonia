import type { ClassContext } from './classContext.ts';
import { cssTypes, describeValue, formatNumber, type CssValue } from './cssValue.ts';
import { parseColor } from './themeColor.ts';
import { defaultsOf, isOwn, namespaces, type ThemeVariables, type VariableSource } from './themeVariables.ts';
import type { ThemeContext } from './themeText.ts';
import { checkVariables, type VariableData } from './variableClass.ts';

/** [name, the Avalonia properties it sets, its color] */
type ClassEntry = [name: string, detail: string, color?: string];

/** [name, the class prefixes it works with, or nothing when it works with every class] */
type VariantEntry = [name: string, prefixes?: string[]];

/** The content of classes.json, written by tools/TwClass.ClassList. */
export interface ClassList {
  tailwind: string;
  /** The CSS color names as #rrggbb. */
  colors: [name: string, color: string][];
  /** Tailwind's default theme: the value as CSS writes it, and in pixels or as #rrggbb. */
  theme: [name: string, text: string, value: string][];
  /** What the classes do with a variable. */
  variables: VariableData;
  variants: VariantEntry[];
  classes: ClassEntry[];
}

export interface Suggestion {
  /** What to insert: a class name, a variant with its colon, or a part of a theme. */
  text: string;
  detail: string;
  color?: string;
  isVariant: boolean;
  /** Whether something else has to follow, so that the next list opens. */
  isOpen: boolean;
}

/** Variants that take any value, such as data-active, nth-3, [&:hover], min-[600px] or @[475px]. They work with every class. */
const freeVariant = /^(?:\[.+\]|data-(?:[\w-]+|\[.+\])|nth-(?:last-)?(?:of-type-)?(?:\d+|\[.+\])|(?:@|@?(?:min|max)-)\[[^[\]]+\])$/;

/** Variants that take another variant, such as has- in group-has-checked. */
const compoundPrefix = /^(?:not|in|has|group|peer)-/;

/** The name of a group, peer or container, such as /item in group-hover/item or @md/item, with the characters that Tailwind takes. */
const relativeName = /(?<=^(?:(?:not|in|has)-)*(?:(?:group|peer)-|@).+)\/[a-zA-Z0-9_.%-]+$/;

function findVariant(list: ClassList, name: string): VariantEntry | undefined {
  const unnamed = name.replace(relativeName, '');
  const listed = list.variants.find(([known]) => known === unnamed);
  return listed ?? (isUnlistedVariant(list, unnamed) ? [name] : undefined);
}

/** Whether this is a variant with a free value (has-[Button]) or a longer combination of listed ones (group-has-checked). */
function isUnlistedVariant(list: ClassList, name: string): boolean {
  if (freeVariant.test(name)) {
    return true;
  }

  const inner = name.replace(compoundPrefix, '');

  // The list has every simple combination that works except those with aria-*, so in-md is not one.
  return inner !== name &&
    (isUnlistedVariant(list, inner) || ((compoundPrefix.test(inner) || inner.startsWith('aria-')) && list.variants.some(([known]) => known === inner)));
}

/** The starts of the classes that work after the variants, or undefined when every class does. */
function findPrefixes(list: ClassList, variants: string[]): string[] | undefined {
  const used = variants.map((name) => findVariant(list, name));

  // Nothing works after an unknown variant, and a variant like placeholder: comes last.
  return used.some((variant, index) => variant === undefined || (variant[1] !== undefined && index < used.length - 1)) ? [] : used.at(-1)?.[1];
}

/**
 * The classes and variants that can stand at the caret, in the order of Tailwind. The Visual Studio extension has the same
 * logic in ClassList.cs, and class-list/class-suggestions.json tests both.
 */
export function suggest(list: ClassList, context: ClassContext): Suggestion[] {
  const prefixes = findPrefixes(list, context.variants);
  const classes = list.classes
    .filter(([name]) => prefixes === undefined || prefixes.some((prefix) => name.startsWith(prefix)))
    // text-sm shares its prefix with text-red-500, but these variants only take colors.
    .filter(([, , color]) => prefixes === undefined || color !== undefined)
    .map(([text, detail, color]): Suggestion => ({ text, detail, color, isVariant: false, isOpen: false }));
  const variants = list.variants
    .filter(([name]) => prefixes === undefined && !context.variants.includes(name))
    .map(([name, only]): Suggestion => ({
      text: `${name}:`,
      detail: only === undefined ? 'Variant' : `Variant for ${only.map((prefix) => `${prefix}<color>`).join(', ')}`,
      isVariant: true,
      isOpen: true,
    }));

  return [...variants, ...classes];
}

/** The place of each of Tailwind's variables in its default theme. */
const placesOf = (list: ClassList) => new Map([...list.theme, ...list.variables.defaults].map(([name], index) => [name, index]));

/** Puts the names of the app first, then Tailwind's in their order. */
function sortNames(places: ReadonlyMap<string, number>, names: Iterable<string>): string[] {
  const placeOf = (name: string) => places.get(name) ?? -1;
  return [...names].sort((one, other) => placeOf(one) - placeOf(other) || (one < other ? -1 : 1));
}

/** The start of a class whose whole value or modifier is a variable, and what follows the name. */
const wholeStart = /[-/](?:\((?:[a-z-]+:)?|\[(?:[a-z-]+:)?var\()$/;
const wholeEnd = /^\)\]?(?:\/|$)/;

/** A name that no theme has. */
const missingName = '--no-such-variable';

/**
 * The theme variables that can stand at the caret in a class: those with a name of the app first, then Tailwind's in their
 * order. The ones that do not fit are left out, except names that say nothing about their type, such as --my-size: they come
 * last, with the reason. The Visual Studio extension has the same logic in ClassList.Variables.cs, and
 * class-list/variable-suggestions.json tests both.
 */
export function suggestVariables(list: ClassList, { variants, variable }: ClassContext, theme: VariableSource): Suggestion[] {
  const { before, rest } = variable!;

  if (findPrefixes(list, variants)?.some((prefix) => before.startsWith(prefix)) === false) {
    return [];
  }

  // The class takes no variable here when it does not matter that there is none: p-4/(--name).
  if (checkVariables(theme, before + missingName + rest).problem?.includes(missingName) !== true) {
    return [];
  }

  const places = placesOf(list);
  const found = sortNames(places, theme.names)
    .map((name) => ({ name, value: theme.find(name), ...checkVariables(theme, before + name + rest) }));
  const fitting = found.filter(({ state }) => state === 'valid');

  // In a longer value, more can have to follow before it is right: shadow-[0_var(--my-size)_4px].
  if (fitting.length === 0 && !(wholeStart.test(before) && wholeEnd.test(rest))) {
    return found.filter(({ state }) => state === 'wrong').map(({ name, value }) => toSuggestion(name, value));
  }

  const others = found.filter(({ name, state }) => state !== 'valid' && !places.has(name) && isOwn(name));
  return [...fitting.map(({ name, value }) => toSuggestion(name, value)), ...others.map(({ name, value, problem }) => toSuggestion(name, value, problem ?? describeGap(name, value)))];

  // The class is right in Tailwind, but the library does not have it.
  function describeGap(name: string, value: CssValue | string): string {
    return typeof value === 'string' ? value : `'${name}' is ${describeValue(value)}, which TwClass does not support here`;
  }

  function toSuggestion(text: string, value: CssValue | string, problem?: string): Suggestion {
    const color = typeof value !== 'string' && value.type === cssTypes.color ? parseColor(value.text, theme.colors) : undefined;
    return { text, detail: problem ?? (typeof value === 'string' ? value : value.text), color, isVariant: false, isOpen: false };
  }
}

/** The classes that show a variable of each kind. The class list has them for every value of the default theme. */
const sampleColor = { name: 'red-500', hex: 'fb2c36' };
const sampleSpacing = { name: '4', pixels: 16 };
const sampleContainer = { name: 'md', pixels: 448 };

/**
 * The class list for a theme: with its new names and values, and without what it takes away. The Visual Studio extension
 * has the same logic in ClassList.cs. The library itself wrote what the tests expect.
 */
export function applyTheme(list: ClassList, theme: ThemeVariables): ClassList {
  const defaults = defaultsOf(list);
  const namesIn = (variables: ThemeVariables, namespace: string) =>
    [...variables.keys()].filter((name) => name.startsWith(namespace)).map((name) => name.slice(namespace.length));
  const known = new Map(list.classes.map((entry) => [entry[0], entry]));

  // The size of a breakpoint decides its place in the list.
  const sizes = (namespace: string) =>
    namesIn(theme, namespace).sort((one, other) => Number(theme.get(namespace + one)) - Number(theme.get(namespace + other)));
  const variants = replaceNames(
    list.variants,
    (name) => {
      const [, prefix, container, value] = /^((?:not-)?(@)?(?:(?:max|min)-)?)([\w-]+)$/.exec(name) ?? [];
      const namespace = container === undefined ? '--breakpoint-' : '--container-';
      return value !== undefined && defaults.has(namespace + value) ? { key: prefix, namespace } : undefined;
    },
    ({ key, namespace }) => sizes(namespace).map((name): VariantEntry => [key + name]),
  );

  const colorPrefixes = prefixesOf(`-${sampleColor.name}`);
  // Masks such as mask-b-from-4 count in --spacing too, but take no names and show no length.
  const spacingPrefixes = prefixesOf('-px');
  const stepPrefixes = new Set([...spacingPrefixes, ...prefixesOf('-2.5')]);
  const containerPrefixes = prefixesOf(`-${sampleContainer.name}`).filter((prefix) => known.get(prefix + sampleContainer.name)![1].endsWith(`=${sampleContainer.pixels}`));
  const unit = theme.get('--spacing');

  const classes = new Map<string, ClassEntry>();

  for (const entry of list.classes) {
    const [name, detail, color] = entry;
    const dash = splitName(name);
    const step = Number(dash.value);

    if (color !== undefined) {
      const prefix = colorPrefixes.find((start) => name.startsWith(start) && defaults.has(`--color-${name.slice(start.length)}`));

      if (prefix !== undefined) {
        const value = theme.get(`--color-${name.slice(prefix.length)}`);

        if (value === color) {
          classes.set(name, entry);
        } else if (value !== undefined) {
          classes.set(name, toColorClass(prefix, name, String(value)));
        }

        continue;
      }
    } else if (stepPrefixes.has(dash.prefix) && /^\d/.test(dash.value) && !Number.isNaN(step)) {
      if (unit !== undefined) {
        classes.set(name, unit === defaults.get('--spacing') ? entry : [name, replaceNumber(detail, step * 4, step * Number(unit))]);
      }

      continue;
    } else if (containerPrefixes.includes(dash.prefix) && defaults.has(`--container-${dash.value}`)) {
      const value = theme.get(`--container-${dash.value}`);

      if (value !== undefined) {
        classes.set(name, [name, replaceNumber(detail, Number(defaults.get(`--container-${dash.value}`)), Number(value))]);
      }

      continue;
    }

    classes.set(name, entry);
  }

  for (const prefix of colorPrefixes) {
    for (const name of namesIn(theme, '--color-').filter((color) => !defaults.has(`--color-${color}`))) {
      classes.set(prefix + name, toColorClass(prefix, prefix + name, String(theme.get(`--color-${name}`))));
    }
  }

  for (const prefix of containerPrefixes) {
    for (const name of sizes('--container-').filter((size) => !defaults.has(`--container-${size}`))) {
      addLength(prefix, name, sampleContainer, Number(theme.get(`--container-${name}`)));
    }
  }

  for (const prefix of spacingPrefixes) {
    for (const name of namesIn(theme, '--spacing-')) {
      addLength(prefix, name.replace('_', '.'), sampleSpacing, Number(theme.get(`--spacing-${name}`)));
    }
  }

  return { ...list, variants, classes: [...classes.values()] };

  function prefixesOf(end: string): string[] {
    return list.classes.filter(([name]) => name.endsWith(end)).map(([name]) => name.slice(0, name.length - end.length + 1));
  }

  function toColorClass(prefix: string, name: string, color: string): ClassEntry {
    return [name, replaceColor(known.get(prefix + sampleColor.name)![1], color), color];
  }

  function addLength(prefix: string, name: string, sample: { name: string; pixels: number }, pixels: number): void {
    classes.set(prefix + name, [prefix + name, replaceNumber(known.get(prefix + sample.name)![1], sample.pixels, pixels)]);
  }
}

/** Puts other names in the place of the first name of each group, and leaves out the rest of the group. */
function replaceNames<Entry extends [name: string, ...rest: unknown[]], Group extends { key: string }>(
  entries: Entry[],
  groupOf: (name: string) => Group | undefined,
  create: (group: Group) => Entry[],
): Entry[] {
  const done = new Set<string>();

  return entries.flatMap((entry) => {
    const group = groupOf(entry[0]);

    if (group === undefined) {
      return [entry];
    }

    const isFirst = !done.has(group.key);
    done.add(group.key);
    return isFirst ? create(group) : [];
  });
}

/** Splits p-2.5 into p- and 2.5. */
function splitName(name: string): { prefix: string; value: string } {
  const end = name.lastIndexOf('-') + 1;
  return { prefix: name.slice(0, end), value: name.slice(end) };
}

/**
 * Avalonia writes the alpha first (#ffrrggbb) in a BoxShadow. A gradient ends in the same color without alpha, and shows
 * only its first and last color here when the color is translucent.
 */
function replaceColor(detail: string, color: string): string {
  const rgb = color.slice(1, 7);
  const alpha = color.slice(7);
  return detail
    .replaceAll(`#ff${sampleColor.hex}`, `#${alpha || 'ff'}${rgb}`)
    .replaceAll(`#${sampleColor.hex}00`, `#${rgb}00`)
    .replaceAll(`#${sampleColor.hex}`, color);
}

function replaceNumber(detail: string, from: number, to: number): string {
  return from === 0 ? detail : detail.replace(/(?<![\w.])\d+(?:\.\d+)?(?![\w.%])/g, (text) => (Number(text) === from ? String(round(to)) : text));
}

/** Rounds to two decimals, and a half to the even one, as the tool does that writes the class list. */
function round(value: number): number {
  const scaled = value * 100;
  const below = Math.floor(scaled);
  const isUp = scaled - below === 0.5 ? below % 2 !== 0 : scaled - below > 0.5;
  return (isUp ? below + 1 : below) / 100;
}

/**
 * The variables that can stand at the caret in Tw.Theme, or the values of the variable there. The Visual Studio extension has
 * the same logic in ClassList.Theme.cs, and class-list/theme-suggestions.json tests both.
 */
export function suggestForTheme(list: ClassList, context: ThemeContext, theme: ThemeVariables): Suggestion[] {
  const toText = (value: number | string) => (typeof value === 'string' ? value : `${formatNumber(value)}px`);
  const toColor = (value: number | string) => (typeof value === 'string' ? value : undefined);
  const { name } = context;

  if (name === undefined) {
    const starts = ['--spacing', ...namespaces].map((text) => ({ text, detail: describeNamespace(text) }));
    const resets = [...namespaces.map((start) => `${start}*`), '--*'].map((text) => ({ text, detail: 'Takes these variables of the default theme away' }));
    const variables = list.theme.filter(([text]) => text !== '--spacing').map(([text, detail, value]) => ({ text, detail, color: text.startsWith('--color-') ? value : undefined }));

    return [...starts, ...variables, ...resets].map((item): Suggestion => ({
      color: undefined,
      ...item,
      text: item.text.endsWith('-') ? item.text : `${item.text}: `,
      isVariant: false,
      isOpen: !item.text.endsWith('-'),
    }));
  }

  const initial = { text: 'initial', detail: 'Takes the variable away', color: undefined, isVariant: false, isOpen: false };

  if (name.endsWith('*')) {
    return [initial];
  }

  const isColorName = name.startsWith('--color-');
  const own = list.theme.filter(([known]) => known === name).map(([, text, value]): Suggestion =>
    ({ text, detail: "Value in Tailwind's default theme", color: isColorName ? value : undefined, isVariant: false, isOpen: false }));
  const references = sortNames(placesOf(list), theme.keys())
    .map((other): [string, number | string] => [other, theme.get(other)!])
    .filter(([other, value]) => other !== name && (typeof value === 'string') === isColorName)
    .map(([other, value]): Suggestion => ({ text: `var(${other})`, detail: toText(value), color: toColor(value), isVariant: false, isOpen: false }));
  const colors = isColorName ? list.colors.map(([text, color]): Suggestion => ({ text, detail: color, color, isVariant: false, isOpen: false })) : [];

  return [...own, initial, ...references, ...colors];
}

function describeNamespace(name: string): string {
  return {
    '--spacing': 'What 1 stands for in p-1, w-1, gap-1, ...',
    '--spacing-': 'A name for p-*, m-*, w-*, gap-*, ...',
    '--breakpoint-': 'A window width for variants such as md:',
    '--container-': 'A size for @md:, w-md, max-w-md, ...',
    '--color-': 'A color for bg-*, text-*, border-*, ...',
  }[name]!;
}
