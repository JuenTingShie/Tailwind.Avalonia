import type { ClassContext } from './classContext.ts';
import { cssTypes, describeValue, formatNumber, readValue, type CssValue } from './cssValue.ts';
import { parseColor } from './themeColor.ts';
import { defaultsOf, isIn, isOwn, isSameKind, isShadow, namespaces, parseThemeValue, partsOf, toCssValue, typeOf, type ThemeVariables, type VariableSource } from './themeVariables.ts';
import type { ThemeContext } from './themeText.ts';
import { checkVariable, checkVariables, findUse, type VariableData } from './variableClass.ts';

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
const sampleRadius = { name: 'md', pixels: 6 };

/** The start of the classes that show another variable, and where its names begin. */
const otherNamespaces = [
  { prefix: /^rounded-(?:[a-z]{1,2}-)?$/, namespace: '--radius-' },
  { prefix: /^(?:backdrop-)?blur-$/, namespace: '--blur-' },
  { prefix: /^perspective-$/, namespace: '--perspective-' },
  { prefix: /^aspect-$/, namespace: '--aspect-' },
  { prefix: /^ease-$/, namespace: '--ease-' },
  { prefix: /^text-$/, namespace: '--text-' },
  { prefix: /^font-$/, namespace: '--font-weight-' },
  { prefix: /^font-$/, namespace: '--font-' },
  { prefix: /^-?tracking-$/, namespace: '--tracking-' },
  { prefix: /^leading-$/, namespace: '--leading-' },
  { prefix: /^shadow-$/, namespace: '--shadow-' },
  { prefix: /^inset-shadow-$/, namespace: '--inset-shadow-' },
  { prefix: /^drop-shadow-$/, namespace: '--drop-shadow-' },
  { prefix: /^text-shadow-$/, namespace: '--text-shadow-' },
  { prefix: /^animate-$/, namespace: '--animate-' },
];

/**
 * The class list for a theme: with its new names and values, and without what it takes away. The Visual Studio extension
 * has the same logic in ClassList.cs. The library itself wrote what the tests expect.
 */
export function applyTheme(list: ClassList, theme: ThemeVariables): ClassList {
  const defaults = defaultsOf(list);
  const namesIn = (variables: ThemeVariables, namespace: string) =>
    [...variables.keys()].filter((name) => isIn(namespace, name)).map((name) => name.slice(namespace.length));
  const known = new Map(list.classes.map((entry) => [entry[0], entry]));

  // The size of a breakpoint decides its place in the list.
  const sizes = (namespace: string) =>
    namesIn(theme, namespace).filter((name) => typeof theme.get(namespace + name) === 'number').sort((one, other) => Number(theme.get(namespace + one)) - Number(theme.get(namespace + other)));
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
  const otherPrefixes = [...new Set(list.classes.map(([name]) => splitName(name).prefix))].flatMap((prefix) =>
    otherNamespaces.filter((item) => item.prefix.test(prefix)).map(({ namespace }) => ({ prefix, namespace })));
  const unit = theme.get('--spacing');
  const colors = new Map(list.colors);
  const classes = new Map<string, ClassEntry>();

  for (const entry of list.classes) {
    const themed = applyTo(entry);

    if (themed !== undefined) {
      classes.set(entry[0], themed);
    }
  }

  addNames(colorPrefixes, '--color-', namesIn(theme, '--color-'));
  addNames(containerPrefixes, '--container-', [...new Set([...sizes('--container-'), ...namesIn(theme, '--container-')])]);
  addNames(spacingPrefixes, '--spacing-', namesIn(theme, '--spacing-'));

  for (const { prefix, namespace } of otherPrefixes) {
    addNames([prefix], namespace, namesIn(theme, namespace));
  }

  return { ...list, variants, classes: [...classes.values()] };

  /** Gives undefined when the theme does not have the class any more. */
  function applyTo(entry: ClassEntry): ClassEntry | undefined {
    const [name, detail, color] = entry;
    const { prefix, value } = splitName(name);
    const step = Number(value);

    if (color !== undefined) {
      const start = colorPrefixes.find((other) => name.startsWith(other) && defaults.has(`--color-${name.slice(other.length)}`));
      return start === undefined ? entry : applyVariable(start, `--color-${name.slice(start.length)}`);
    }

    if (stepPrefixes.has(prefix) && /^\d/.test(value) && !Number.isNaN(step)) {
      return unit === defaults.get('--spacing') || (step === 0 && unit !== undefined) ? entry
        : typeof unit === 'number' ? [name, replaceNumber(detail, step * 4, step * unit)]
        : unit === undefined ? undefined
        : describe(prefix, name, '--spacing', multiply(unit, step));
    }

    if (containerPrefixes.includes(prefix) && defaults.has(`--container-${value}`)) {
      return applyVariable(prefix, `--container-${value}`);
    }

    if (/^ring(?:-\d+)?$/.test(name)) {
      return applyRing(entry);
    }

    const other = otherPrefixes.find((item) => {
      const variable = item.namespace + name.slice(item.prefix.length);
      return name.startsWith(item.prefix) && defaults.has(variable) && isIn(item.namespace, variable);
    });

    if (other !== undefined) {
      return applyVariable(other.prefix, other.namespace + name.slice(other.prefix.length));
    }

    return applyDuration(entry);

    function applyVariable(start: string, variable: string): ClassEntry | undefined {
      const current = theme.get(variable);
      return current === undefined ? undefined : current === defaults.get(variable) && !hasOtherParts(variable) ? entry : createClass(start, name, variable, current);
    }
  }

  /** A ring without a color class. The problems have a mistake in the two variables, which changes nothing here. */
  function applyRing([name, original]: ClassEntry): ClassEntry {
    const width = name === 'ring' ? theme.get('--default-ring-width') : undefined;

    if (typeof width === 'string') {
      return describe('ring-', name, '--default-ring-width', toCssValue(width, colors))!;
    }

    const detail = width === 0 ? known.get('ring-0')![1] : width === undefined ? original : replaceNumber(original, 1, width);
    const color = parseColor(String(theme.get('--default-ring-color') ?? ''), colors);
    return [name, color === undefined ? detail : detail.replace(' Black', ` ${color}`)];
  }

  /** The variables that belong to a font size or a font count too. */
  function hasOtherParts(variable: string): boolean {
    return JSON.stringify(partsOf(theme, variable)) !== JSON.stringify(partsOf(defaults, variable));
  }

  /** Transitions last as long as the theme says. A duration that is the same shows nothing. */
  function applyDuration(entry: ClassEntry): ClassEntry {
    const milliseconds = toMilliseconds(theme.get('--default-transition-duration'));
    const original = toMilliseconds(defaults.get('--default-transition-duration'));
    const [name, detail] = entry;
    const own = /^duration-(\d+)$/.exec(name)?.[1];
    const replace = (text: string, value: number) => text.replaceAll(` ${original}ms`, ` ${value}ms`);

    if (milliseconds === original) {
      return entry;
    }

    return own !== undefined ? [name, Number(own) === milliseconds ? '' : `${replace(known.get('transition')![1], Number(own))} (with transition)`]
      : name === 'transition' || name.startsWith('transition-') ? [name, replace(detail, milliseconds)]
      : entry;
  }

  function addNames(prefixes: string[], namespace: string, names: string[]): void {
    for (const prefix of prefixes) {
      for (const name of names.filter((other) => !defaults.has(namespace + other))) {
        // As in Tailwind, one with an underscore is for a class with a dot.
        const text = prefix + (namespace === '--color-' || isShadow(namespace) ? name : name.replaceAll('_', '.'));

        // Another variable or class comes first: a color before a font size, a line height before a space, and a shadow
        // before a color.
        if (((namespace === '--text-' || namespace === '--font-weight-') && classes.has(text)) ||
          (namespace === '--spacing-' && prefix === 'leading-' && theme.has(`--leading-${name}`)) ||
          (namespace === '--color-' && prefix.endsWith('shadow-') && theme.has(`--${prefix}${name}`)) ||
          (isShadow(namespace) && (name === 'none' || name === 'inherit'))) {
          continue;
        }

        const entry = createClass(prefix, text, namespace + name, theme.get(namespace + name)!);

        if (entry === undefined) {
          classes.delete(text);
        } else {
          classes.set(text, entry);
        }
      }
    }
  }

  /** Makes a class with the value that the theme has for its variable, or gives undefined when it cannot have it. */
  function createClass(prefix: string, name: string, variable: string, value: number | string): ClassEntry | undefined {
    if (variable.startsWith('--color-') && value.toString().startsWith('#')) {
      const color = String(value);
      return [name, replaceColor(known.get(prefix + sampleColor.name)![1], color), color];
    }

    const sample = variable.startsWith('--spacing-') ? sampleSpacing
      : variable.startsWith('--container-') ? sampleContainer
      : variable.startsWith('--radius-') ? sampleRadius
      : undefined;

    return typeof value === 'number' && sample !== undefined
      ? [name, replaceNumber(known.get(prefix + sample.name)![1], sample.pixels, value)]
      : describe(prefix, name, variable, typeOf(variable, toCssValue(value, colors)));
  }

  /** Describes a class whose value shows in no property as it is: "ratio=4 / 3" for aspect-photo. */
  function describe(prefix: string, name: string, variable: string, value: CssValue): ClassEntry | undefined {
    const isNegative = prefix.startsWith('-');
    const root = prefix.slice(isNegative ? 1 : 0, -1);
    const hint = isIn('--color-', variable) ? 'color' : isIn('--text-', variable) ? 'length' : isIn('--font-', variable) ? 'family-name' : variable === '--default-ring-width' ? 'length' : '';
    const use = findUse(list.variables.uses, root, hint);
    const text = !isNegative ? value.text : value.text.startsWith('-') ? value.text.slice(1) : `-${value.text}`;

    // Masks do not know the color of the text.
    if (use === undefined || (root.startsWith('mask-') && value.text.toLowerCase() === 'currentcolor')) {
      return undefined;
    }

    const parts = partsOf(theme, variable).map((part) =>
      `; ${part.root === undefined ? 'font variations' : list.variables.uses[part.root].purpose.slice('the '.length)}=${toCssValue(part.value, colors).text}`);
    const show = (shown: string): ClassEntry => [name, `${use.purpose.slice('the '.length)}=${shown}${parts.join('')}`];

    // --spacing itself is multiplied, and CSS takes 0 for a result that is too small.
    if (variable === '--spacing') {
      const { type } = readValue(text, colors);
      return (type & use.accepts) !== 0 ? show(text) : (type & (cssTypes.negativeLength | cssTypes.negativePercentage)) !== 0 ? show('0px') : undefined;
    }

    // A shadow of the theme fits its classes, also with the word inset.
    return isShadow(variable) || checkVariable({ data: list.variables, colors }, { root, isNegative, use }, variable, value).state === 'valid' ? show(text) : undefined;
  }

  function multiply(value: string, steps: number): CssValue {
    const [, number, end] = /^([+-]?[\d.]+)(.*)$/.exec(value)!;
    return readValue(formatNumber(Number(number) * steps) + end, colors);
  }

  function prefixesOf(end: string): string[] {
    return list.classes.filter(([name]) => name.endsWith(end)).map(([name]) => name.slice(0, name.length - end.length + 1));
  }
}

/** Without a duration, a transition ends at once. */
function toMilliseconds(time: number | string | undefined): number {
  const [, number, unit] = /^([\d.]+)(m?s)$/i.exec(String(time)) ?? [];
  return number === undefined ? 0 : Number(number) * (unit.toLowerCase() === 's' ? 1000 : 1);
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
  const toColor = (value: number | string) => (String(value).startsWith('#') ? String(value) : undefined);
  const { name } = context;

  if (name === undefined) {
    const starts = ['--spacing', ...namespaces, '--default-ring-width', '--default-ring-color'].map((text) => ({ text, detail: describeNamespace(text) }));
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

  const names = new Map(list.colors);
  const isColorName = name.startsWith('--color-') || name === '--default-ring-color';
  const own = list.theme.filter(([known]) => known === name).map(([, text, value]): Suggestion =>
    ({ text, detail: "Value in Tailwind's default theme", color: isColorName ? value : undefined, isVariant: false, isOpen: false }));
  const references = sortNames(placesOf(list), theme.keys())
    .map((other): [string, number | string] => [other, theme.get(other)!])
    .filter(([other, value]) => other !== name && isSameKind(name, other) && parseThemeValue(list, names, name, toCssValue(value, names).text) !== undefined)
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
    '--radius-': 'A radius for rounded-*, rounded-t-*, ...',
    '--blur-': 'A radius for blur-* and backdrop-blur-*',
    '--perspective-': 'A distance for perspective-*',
    '--aspect-': 'A ratio for aspect-*',
    '--ease-': 'An easing for ease-*',
    '--text-': 'A font size for text-*',
    '--font-weight-': 'A font weight for font-*',
    '--font-': 'A list of fonts for font-*',
    '--tracking-': 'A letter spacing for tracking-*',
    '--leading-': 'A line height for leading-* and text-sm/*',
    '--shadow-': 'A shadow for shadow-*',
    '--inset-shadow-': 'A shadow for inset-shadow-*, with the word inset',
    '--drop-shadow-': 'A shadow for drop-shadow-*',
    '--text-shadow-': 'A shadow for text-shadow-*',
    '--animate-': 'An animation for animate-*, with its @keyframes in the theme too',
    '--default-ring-width': 'The width of ring',
    '--default-ring-color': 'The color of ring-* without a color class',
  }[name]!;
}
