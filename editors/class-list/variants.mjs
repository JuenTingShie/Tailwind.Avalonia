// Writes the order of Tailwind's variants for the editor extensions, which sort classes with it.
// variant-order.json has each variant with its kind:
//   static       the whole variant, such as hover
//   functional   takes a value: data-active, nth-3
//   compound     takes another variant: group-hover
// Of the breakpoints and container sizes it only has min, max, @ and @max. Those sort by their size, and md and min-md
// have the same place.
// sort-cases.json has lists of classes in the order of Tailwind, for the tests.
import { readFileSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { __unstable__loadDesignSystem as loadDesignSystem } from 'tailwindcss';

const require = createRequire(import.meta.url);
const css = readFileSync(require.resolve('tailwindcss/index.css'), 'utf8');
const designSystem = await loadDesignSystem(css, { base: import.meta.dirname });
const utilities = JSON.parse(readFileSync(new URL('order-cases.json', import.meta.url), 'utf8'));

const known = [...designSystem.variants.entries()];
const minOrder = designSystem.variants.get('min').order;
const variants = known
  .filter(([name, { order }]) => name !== '@min' && (order !== minOrder || name === 'min'))
  .sort(([, left], [, right]) => left.order - right.order)
  .map(([name, { kind }]) => [name, kind]);

// Values that the list of Tailwind does not have. All sizes are in rem: Tailwind sorts by the unit first.
const extra = [
  'data-active', 'data-b', 'data-[size=large]', 'aria-[sort=ascending]', 'nth-3', 'nth-10', 'nth-[2n+1]', 'nth-last-2', 'supports-[display:grid]', 'supports-grid',
  'min-[10rem]', 'min-[50rem]', 'max-[10rem]', 'max-[50rem]', '@[10rem]', '@min-[50rem]', '@max-[10rem]', '@md/main', '@max-md/main', '[&:hover]', '[&_Button]', '[.active]',
  'group-hover/item', 'group-hover/other', 'group-[.active]', 'group-[.active]/item', 'group-data-active', 'group-has-checked', 'peer-checked/item', 'has-[Button]',
  'has-checked', 'in-focus', 'in-[.active]', 'not-hover', 'not-md', 'not-max-md', 'not-[.active]', 'not-group-hover',
];
const names = designSystem.getVariants().flatMap(({ name, values, hasDash, isArbitrary }) =>
  values.length === 0 ? (isArbitrary ? [] : [name]) : values.map((value) => (value === 'DEFAULT' ? name : `${name}${hasDash ? '-' : ''}${value}`)));
const all = [...new Set([...names, ...extra])].filter((name) => designSystem.candidatesToCss([`${name}:p-4`])[0] !== null);

// Always the same lists: about half of the classes have a variant, and some have two.
let seed = 1;
const next = (count) => {
  seed = (seed * 48271) % 2147483647;
  return seed % count;
};
const pick = (from) => from[next(from.length)];
const common = ['hover', 'focus', 'dark', 'md', 'lg', 'group-hover'];
const pickVariant = () => pick(next(2) === 0 ? common : all);
const mixed = Array.from({ length: 200 }, () =>
  Array.from({ length: 4 + next(12) }, () => {
    const count = [0, 0, 1, 1, 2][next(5)];
    return [...Array.from({ length: count }, pickVariant), pick(utilities)].join(':') + (next(10) === 0 ? '!' : '');
  }));

const cases = [all.map((name) => `${name}:p-4`), ...mixed].map(sort);

writeFileSync(new URL('variant-order.json', import.meta.url), `[\n${variants.map((entry) => JSON.stringify(entry)).join(',\n')}\n]\n`);
writeFileSync(new URL('sort-cases.json', import.meta.url), `${JSON.stringify(cases, null, 1)}\n`);
console.log(`${variants.length} variants, ${cases.length} lists`);

/** Sorts as the official Prettier plugin does, which also takes duplicates away. */
function sort(classes) {
  const places = designSystem.getClassOrder([...new Set(classes)]).filter(([, place]) => place !== null);
  return places.sort(([, left], [, right]) => (left < right ? -1 : 1)).map(([name]) => name).join(' ');
}
