// Compares which classes TwClass takes with which ones Tailwind CSS takes. Fails when a difference is not in differences.json,
// or when an entry there is no longer needed. See README.md in this folder.
// Usage: node tools/tailwind-comparison/compare.mjs [--all]
// --all prints every class of a group instead of the first ones.
import { execFile, execFileSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { availableParallelism, tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { promisify } from 'node:util';
import { makeArbitraryNames, makeNumberNames, makePlainNames, makeVariantNames } from './names.mjs';

const root = fileURLToPath(new URL('../../', import.meta.url));
// The version of Tailwind is the one of the class list, and the browser the one of the website tests.
const fromClassList = createRequire(join(root, 'editors/class-list/package.json'));
const fromWebsite = createRequire(join(root, 'samples/TwClass.Sample.Web/package.json'));
const readTailwind = (file) => readFileSync(fromClassList.resolve(`tailwindcss/${file}`), 'utf8');

const { __unstable__loadDesignSystem: loadDesignSystem } = fromClassList('tailwindcss');
const designSystem = await loadDesignSystem(readTailwind('index.css'), { base: root });
const { tailwind, classes } = JSON.parse(readFileSync(join(root, 'editors/class-list/candidates.json'), 'utf8'));
const { version } = JSON.parse(readTailwind('package.json'));

if (version !== tailwind) {
  throw new Error(`Tailwind CSS ${version} is installed, and the class list is for ${tailwind}. Run npm ci in editors/class-list.`);
}

const plain = makePlainNames(designSystem, classes);
const names = [...new Set([...plain, ...makeNumberNames(plain), ...makeArbitraryNames(designSystem), ...makeVariantNames()])];
const css = designSystem.candidatesToCss(names);
const inTailwind = new Set(names.filter((_, index) => css[index]));

// Tailwind makes CSS for almost any value in brackets, and for some numbers that CSS does not have, such as col-0. Whether
// a class works is up to the browser.
const [invalid, inLibrary] = await Promise.all([
  findInvalid(names.map((name, index) => [name, css[index]]).filter(([, rule]) => rule)),
  askLibrary(names),
]);

const differences = JSON.parse(readFileSync(new URL('differences.json', import.meta.url), 'utf8'))
  .flatMap(({ only, classes: patterns }) => patterns.map((text) => ({ only, text, pattern: new RegExp(`^(?:${text})$`), count: 0 })));
const unexplained = { library: [], tailwind: [] };

for (const name of names) {
  const works = inTailwind.has(name) && !invalid.has(name);

  if (works === inLibrary.has(name)) {
    continue;
  }

  const only = works ? 'tailwind' : 'library';
  const entry = differences.find((candidate) => candidate.only === only && candidate.pattern.test(name));

  if (entry) {
    entry.count++;
  } else {
    unexplained[only].push(name);
  }
}

console.log(`Tailwind CSS ${version}: compared ${names.length} names. ${inTailwind.size - invalid.size} work there, ${inLibrary.size} in TwClass.`);

for (const { only, text, count } of differences) {
  console.log(`${String(count).padStart(7)} only in ${only}: ${text}`);
}

const unused = differences.filter(({ count }) => count === 0);
report('Only TwClass takes these, and differences.json does not say why:', unexplained.library);
report('Only Tailwind takes these, and differences.json does not say why:', unexplained.tailwind);
report('These entries of differences.json match nothing and can be removed:', unused.map(({ text }) => text));
process.exitCode = unexplained.library.length + unexplained.tailwind.length + unused.length === 0 ? 0 : 1;

function report(title, list) {
  if (list.length === 0) {
    return;
  }

  console.error(`\n${title} (${list.length})`);

  // Grouped by what comes before the value: "w-" with "[2cm] [4pt]".
  const groups = Map.groupBy(list, (name) => /^.*?-(?=[\d.+[(٣]|-[\d[])/.exec(name)?.[0] ?? '');

  for (const [prefix, members] of groups) {
    const shown = process.argv.includes('--all') ? members : members.slice(0, 12);
    const more = members.length > shown.length ? ` and ${members.length - shown.length} more` : '';
    console.error(`  ${prefix ? `${prefix}: ` : ''}${shown.map((name) => name.slice(prefix.length)).join('  ')}${more}`);
  }
}

/** The names whose CSS the browser drops. */
async function findInvalid(rules) {
  const { chromium } = fromWebsite('@playwright/test');
  const browser = await chromium.launch({ channel: 'chrome' });

  try {
    const page = await browser.newPage();
    const theme = readTailwind('theme.css');
    return new Set(await page.evaluate(dropsDeclaration, [rules, theme]));
  } finally {
    await browser.close();
  }
}

/** Runs in the browser. Puts the values of the variables in, because a browser takes any declaration with var() in it. */
function dropsDeclaration([rules, themeCss]) {
  const readVariables = (text) => new Map([...text.matchAll(/^\s*(--[\w-]+):\s*([^;]+);/gm)].map(([, name, value]) => [name, value]));
  const theme = readVariables(themeCss);

  const resolve = (value, sources, depth = 0) => {
    const start = value.indexOf('var(');

    if (start < 0 || depth > 20) {
      return value.trim();
    }

    let end = start + 4;

    for (let open = 1; open > 0; end++) {
      open += value[end] === '(' ? 1 : value[end] === ')' ? -1 : 0;
    }

    const [, name, fallback = ''] = /^\s*(--[\w-]+)\s*(?:,([\s\S]*))?$/.exec(value.slice(start + 4, end - 1));
    const own = sources[0];
    let found = sources.map((source) => source.get(name)).find((candidate) => candidate !== undefined);

    if (name.endsWith('-stops') && !own.has(name)) {
      // The colors of a gradient come from other classes. The class itself only gives its direction.
      const direction = fallback || own.get('--tw-gradient-position');
      found = `${name === '--tw-mask-conic-stops' ? 'from ' : ''}${direction}, red, blue`;
    } else if (/^(?:inherit|initial)$/.test(found)) {
      found = 'red';
    }

    return resolve(value.slice(0, start) + (found ?? fallback) + value.slice(end), sources, depth + 1);
  };

  return rules.filter(([, rule]) => {
    const [body] = rule.split('@property');
    const initial = new Map([...rule.matchAll(/@property (--[\w-]+) \{([^}]*)\}/g)]
      .map(([, name, content]) => [name, /initial-value: ([^;]+);/.exec(content)?.[1]])
      .filter(([, value]) => value !== undefined));
    const declarations = [...body.replace(/@supports[^{]*\{[^}]*\}/g, '').matchAll(/(?<=[{;}]\s*)([\w-]+):\s*([^;{}]+);/g)];
    const own = readVariables(body);
    // A variable for another class shows no mistake by itself, so the ones with a color or a place are checked as such.
    const findProperty = (name) =>
      /^--.*-(?:color|gradient-(?:from|via|to))$/.test(name) ? 'color' : name === '--tw-mask-radial-position' ? 'object-position' : name;
    // Chrome only knows the smoothing of fonts on a Mac.
    const checked = declarations
      .map(([, name, value]) => [findProperty(name), value])
      .filter(([property]) => !property.startsWith('--') && !property.endsWith('font-smoothing'));

    return !checked.every(([property, value]) => {
      const resolved = resolve(value, [own, initial, theme]);
      // A filter without a value is none.
      return resolved === '' || CSS.supports(property, resolved) || CSS.supports(property.replace(/^-webkit-/, ''), resolved);
    });
  }).map(([name]) => name);
}

/** The names that TwClass takes on at least one kind of control. Several processes share the names. */
async function askLibrary(list) {
  const project = 'tools/TwClass.ClassList';
  const folder = mkdtempSync(join(tmpdir(), 'tailwind-comparison-'));
  const parts = Math.max(1, Math.min(8, Math.floor(availableParallelism() / 2)));

  try {
    execFileSync('dotnet', ['build', project, '-c', 'Release'], { cwd: root, stdio: ['ignore', 'ignore', 'inherit'] });

    const accepted = await Promise.all(Array.from({ length: parts }, async (_, part) => {
      const [input, output] = [join(folder, `names-${part}.json`), join(folder, `accepted-${part}.json`)];
      writeFileSync(input, JSON.stringify(list.filter((_, index) => index % parts === part)));
      await promisify(execFile)('dotnet', ['run', '--project', project, '-c', 'Release', '--no-build', '--', '--accepted', input, output], { cwd: root });
      return JSON.parse(readFileSync(output, 'utf8'));
    }));

    return new Set(accepted.flat());
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
}
