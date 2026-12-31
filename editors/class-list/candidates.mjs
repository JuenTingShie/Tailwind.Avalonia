// Writes every class and variant that Tailwind CSS itself knows to candidates.json, and the theme variables of the
// namespaces that TwClass has. The class list tool then asks TwClass which of the classes it supports.
import { readFileSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { __unstable__loadDesignSystem as loadDesignSystem } from 'tailwindcss';

const require = createRequire(import.meta.url);
const { version } = require('tailwindcss/package.json');
const css = readFileSync(require.resolve('tailwindcss/index.css'), 'utf8');
const designSystem = await loadDesignSystem(css, { base: import.meta.dirname });

// Tailwind leaves group and peer out of its list, because they have no CSS of their own, and also @container-size and
// the two that take the filters away.
const classes = [...designSystem.getClassList().map(([name]) => name), '@container-size', 'backdrop-filter-none', 'filter-none', 'group', 'peer'];
const listed = designSystem.getVariants();
const nameWith = (name, value) => (name === '@' ? `@${value}` : `${name}-${value}`);

// not-@ and not-max stand for not-@md and not-max-md, with every size of the variant inside.
const sizes = new Map(
  listed.filter(({ name }) => /^@|^(?:min|max)$/.test(name)).map(({ name, values }) => [name, values.map((value) => nameWith(name, value))]),
);
const variants = listed.flatMap(({ name, values }) => {
  if (values.length === 0) {
    return [name];
  }

  const expanded = name === 'not' ? values.flatMap((value) => sizes.get(value) ?? [value]) : values;
  return expanded.map((value) => nameWith(name, value));
});

// The last block has names of older versions, which are not in the documentation.
const [themeCss] = readFileSync(require.resolve('tailwindcss/theme.css'), 'utf8').split('/* Deprecated */');
const names = 'spacing|(?:breakpoint|color|container|radius|blur|perspective|aspect|ease|animate|text|font|tracking|leading|(?:inset-|drop-|text-)?shadow)-[\\w-]+|default-transition-[\\w-]+';
const theme = [...themeCss.matchAll(new RegExp(`^\\s*(--(?:${names})):\\s*([^;]+);`, 'gm'))]
  .map(([, name, value]) => [name, simplify(value)]);

// A list of fonts has several lines, and the line heights are divisions, which a theme of TwClass cannot have.
function simplify(value) {
  const [, one, other] = /^calc\(([\d.]+) \/ ([\d.]+)\)$/.exec(value) ?? [];
  return one === undefined ? value.trim().replace(/\s+/g, ' ') : String(Number((one / other).toFixed(10)));
}

const output = JSON.stringify({ tailwind: version, theme, variants, classes }, null, 1);
writeFileSync(new URL('candidates.json', import.meta.url), `${output}\n`);
console.log(`Tailwind CSS ${version}: ${classes.length} classes, ${variants.length} variants`);
