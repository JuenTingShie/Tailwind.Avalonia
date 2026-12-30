import { indexOutsideBrackets } from './classContext.ts';
import type { OrderData } from './classOrder.ts';
import type { ThemeVariables } from './themeVariables.ts';

/** A variant as Tailwind compares it. */
export interface Variant {
  /** The place in variant-order.json. A selector such as [&:hover] comes after all others. */
  place: number;
  /** The size of a breakpoint or container in pixels, turned around for max-*, where the widest comes first. */
  size?: number;
  /** The variant that group-*, not-* and others take. */
  inner?: Variant;
  /** What data-*, aria-* and others take, or the selector. */
  value?: string;
  isArbitrary?: boolean;
  /** The name of a group or peer, such as item in group-hover/item. */
  modifier?: string;
}

/** Variants that take a size, and the variables with their names. @min-md is the same as @md. */
const sizePattern = /^(max-|min-|@max-|@min-|@)(.+)$/;

/** Reads a variant without its colon, or gives undefined when Tailwind and the theme do not have it. */
export function parseVariant(data: OrderData, theme: ThemeVariables, name: string): Variant | undefined {
  if (isBracketed(name)) {
    return { place: data.variants.size, value: toSelector(name), isArbitrary: true };
  }

  const known = data.variants.get(name);

  if (known?.kind === 'static') {
    return { place: known.place };
  }

  const breakpoint = theme.get(`--breakpoint-${name}`);

  if (breakpoint !== undefined) {
    return { place: data.variants.get('min')!.place, size: Number(breakpoint) };
  }

  const slash = indexOutsideBrackets(name, '/');
  const plain = slash < 0 ? name : name.slice(0, slash);
  const modifier = slash < 0 ? undefined : name.slice(slash + 1);
  const [, start, sizeName] = sizePattern.exec(plain) ?? [];

  if (start !== undefined) {
    const isContainer = start.startsWith('@');
    const root = start === '@' || start === '@min-' ? '@' : start.slice(0, -1);
    const size = isBracketed(sizeName) ? toPixels(sizeName.slice(1, -1)) : theme.get((isContainer ? '--container-' : '--breakpoint-') + sizeName);

    if (size === undefined || (modifier !== undefined && !isContainer)) {
      return undefined;
    }

    return { place: data.variants.get(root)!.place, size: root.endsWith('max') ? -size : Number(size) };
  }

  // nth-last-of-type-3 starts with nth-last- too, so the longest name counts.
  for (let dash = indexOfLastDash(plain); dash > 0; dash = plain.lastIndexOf('-', dash - 1)) {
    const root = data.variants.get(plain.slice(0, dash));
    const value = plain.slice(dash + 1);

    if (root?.kind === 'compound') {
      const inner = parseVariant(data, theme, value);
      return inner === undefined ? undefined : { place: root.place, inner, modifier };
    }

    if (root?.kind === 'functional' && value !== '' && modifier === undefined) {
      const isArbitrary = isBracketed(value);
      const isValid = isArbitrary || !plain.startsWith('nth-') || /^\d+$/.test(value);
      return isValid ? { place: root.place, value: isArbitrary ? value.slice(1, -1) : value, isArbitrary } : undefined;
    }
  }

  return undefined;
}

/** Compares two variants as Tailwind does. Variants that are equal have the same place, such as md and min-md. */
export function compareVariants(left: Variant, right: Variant): number {
  if (left.place !== right.place) {
    return left.place - right.place;
  }

  if (left.size !== undefined && right.size !== undefined) {
    return left.size - right.size;
  }

  if (left.inner !== undefined && right.inner !== undefined) {
    return compareVariants(left.inner, right.inner) || compareTexts(left.modifier, right.modifier);
  }

  return Number(left.isArbitrary ?? false) - Number(right.isArbitrary ?? false) || compareTexts(left.value, right.value);
}

/** The variants of a class, the last one of Tailwind's order first. Written twice, a variant counts once. */
export function toVariantKey(variants: Variant[]): Variant[] {
  return [...variants].sort((left, right) => compareVariants(right, left)).filter((variant, index, all) => index === 0 || compareVariants(all[index - 1], variant) !== 0);
}

/** Compares the variants of two classes: the last ones first, and the next ones when those are the same. */
export function compareVariantKeys(left: Variant[], right: Variant[]): number {
  const index = left.findIndex((variant, at) => right[at] === undefined || compareVariants(variant, right[at]) !== 0);

  if (index < 0) {
    return left.length - right.length;
  }

  return right[index] === undefined ? 1 : compareVariants(left[index], right[index]);
}

/** Something without a name comes before one with a name. */
function compareTexts(left: string | undefined, right: string | undefined): number {
  return left === right ? 0 : left === undefined ? -1 : right === undefined ? 1 : left < right ? -1 : 1;
}

function isBracketed(text: string): boolean {
  return text.length > 2 && text.startsWith('[') && text.endsWith(']');
}

/** The dash before the value, which can have dashes itself: data-[a-b=c]. */
function indexOfLastDash(name: string): number {
  const bracket = name.indexOf('-[');
  return bracket < 0 ? name.lastIndexOf('-') : bracket;
}

/** Tailwind sorts selectors as it writes them into the style sheet. */
function toSelector(variant: string): string {
  const selector = variant.slice(1, -1).replaceAll('_', ' ').trim();
  return selector.startsWith('@') || selector.includes('&') ? selector : `&:is(${selector})`;
}

/** Undefined for a size that says nothing here, such as 50vw. */
function toPixels(text: string): number | undefined {
  const [, number, unit] = /^(\d+|\d*\.\d+)(px|rem|em)?$/i.exec(text) ?? [];
  return number === undefined ? undefined : Number(number) * (unit === undefined || unit.toLowerCase() === 'px' ? 1 : 16);
}
