// Writes every class and variant that Tailwind CSS itself knows to candidates.json. The class list tool then asks
// Tailwind.Avalonia which of them it supports.
import { readFileSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { __unstable__loadDesignSystem as loadDesignSystem } from 'tailwindcss';

const require = createRequire(import.meta.url);
const { version } = require('tailwindcss/package.json');
const css = readFileSync(require.resolve('tailwindcss/index.css'), 'utf8');
const designSystem = await loadDesignSystem(css, { base: import.meta.dirname });

// Tailwind leaves group and peer out of its list, because they have no CSS of their own.
const classes = [...designSystem.getClassList().map(([name]) => name), 'group', 'peer'];
const variants = designSystem
  .getVariants()
  .flatMap(({ name, values }) => (values.length === 0 ? [name] : values.map((value) => `${name}-${value}`)));

const output = JSON.stringify({ tailwind: version, variants, classes }, null, 1);
writeFileSync(new URL('candidates.json', import.meta.url), `${output}\n`);
console.log(`Tailwind CSS ${version}: ${classes.length} classes, ${variants.length} variants`);
