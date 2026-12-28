// Writes every class and variant that Tailwind CSS itself knows to candidates.json. The class list tool then asks
// TailwindCSS.Avalonia which of them it supports.
import { readFileSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { __unstable__loadDesignSystem as loadDesignSystem } from 'tailwindcss';

const require = createRequire(import.meta.url);
const { version } = require('tailwindcss/package.json');
const css = readFileSync(require.resolve('tailwindcss/index.css'), 'utf8');
const designSystem = await loadDesignSystem(css, { base: import.meta.dirname });

// Tailwind leaves group and peer out of its list, because they have no CSS of their own, and also @container-size.
const classes = [...designSystem.getClassList().map(([name]) => name), '@container-size', 'group', 'peer'];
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

const output = JSON.stringify({ tailwind: version, variants, classes }, null, 1);
writeFileSync(new URL('candidates.json', import.meta.url), `${output}\n`);
console.log(`Tailwind CSS ${version}: ${classes.length} classes, ${variants.length} variants`);
