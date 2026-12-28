import type { ClassContext } from './classContext.ts';

/** [name, the Avalonia properties it sets, its color] */
type ClassEntry = [name: string, detail: string, color?: string];

/** [name, the class prefixes it works with, or nothing when it works with every class] */
type VariantEntry = [name: string, prefixes?: string[]];

/** The content of classes.json, written by tools/TailwindCSS.Avalonia.ClassList. */
export interface ClassList {
  tailwind: string;
  variants: VariantEntry[];
  classes: ClassEntry[];
}

export interface Suggestion {
  /** What to insert: a class name, or a variant with its colon. */
  text: string;
  detail: string;
  color?: string;
  isVariant: boolean;
}

/** Variants that take any value, such as data-active, nth-3, [&:hover], min-[600px] or @[475px]. They work with every class. */
const freeVariant = /^(?:\[.+\]|data-(?:[\w-]+|\[.+\])|nth-(?:last-)?(?:of-type-)?(?:\d+|\[.+\])|(?:@|@?(?:min|max)-)\[[^[\]]+\])$/;

/** Variants that take another variant, such as has- in group-has-checked. */
const compoundPrefix = /^(?:not|in|has|group|peer)-/;

/** The name of a group, peer or container, such as /item in group-hover/item or @md/item. A slash inside brackets belongs to the value. */
const relativeName = /(?<=^(?:(?:not|in|has)-)*(?:(?:group|peer)-|@).+)\/[^/\]]+$/;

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

/** The classes and variants that can stand at the caret, in the order of Tailwind. */
export function suggest(list: ClassList, context: ClassContext): Suggestion[] {
  const used = context.variants.map((name) => findVariant(list, name));

  // Nothing works after an unknown variant, and a variant like placeholder: comes last.
  if (used.some((variant, index) => variant === undefined || (variant[1] !== undefined && index < used.length - 1))) {
    return [];
  }

  const prefixes = used.at(-1)?.[1];
  const classes = list.classes
    .filter(([name]) => prefixes === undefined || prefixes.some((prefix) => name.startsWith(prefix)))
    // text-sm shares its prefix with text-red-500, but these variants only take colors.
    .filter(([, , color]) => prefixes === undefined || color !== undefined)
    .map(([text, detail, color]): Suggestion => ({ text, detail, color, isVariant: false }));
  const variants = list.variants
    .filter(([name]) => prefixes === undefined && !context.variants.includes(name))
    .map(([name, only]): Suggestion => ({
      text: `${name}:`,
      detail: only === undefined ? 'Variant' : `Variant for ${only.map((prefix) => `${prefix}<color>`).join(', ')}`,
      isVariant: true,
    }));

  return [...variants, ...classes];
}
