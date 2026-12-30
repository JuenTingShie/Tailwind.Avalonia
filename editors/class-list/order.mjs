// Writes the order in which Tailwind CSS puts its classes into the style sheet, which decides which of two classes wins.
// Every line of class-order.txt is one place in that order. Classes in the same place are sorted by name. A line has:
//   block        the class with this name
//   bg-*         every other class that starts with bg-
//   bg-0         those whose value starts with a digit
//   bg-[#]       arbitrary colors
//   bg-[0]       other arbitrary values that start with a number
//   bg-[*]       the other arbitrary values
//   bg-(*)       variables: bg-(--name) and bg-[var(--name)]
//   bg-(length)  variables and arbitrary values with this type hint: bg-(length:--name) and bg-[length:4px]
//   shadow-*/    the same with a modifier (shadow-lg/50), where that changes the place
// order-cases.json has classes in the right order, for the tests.
// variable-cases.json has the same for classes with a variable.
// class-properties.json has the CSS properties that the classes of each pattern set, one line for each group of properties.
// A class that sets others than the rest of its pattern is there with its name.
// The editor extensions find out with it which classes have no effect, so a pattern for a variable is also there when it sets
// others than the wider pattern.
import { readFileSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { __unstable__loadDesignSystem as loadDesignSystem } from 'tailwindcss';

const require = createRequire(import.meta.url);
const css = readFileSync(require.resolve('tailwindcss/index.css'), 'utf8');
const designSystem = await loadDesignSystem(css, { base: import.meta.dirname });
const { classes } = JSON.parse(readFileSync(new URL('candidates.json', import.meta.url), 'utf8'));

// Tailwind also knows some that it leaves out of its list, such as rounded and bg-gradient-to-r.
const names = new Set([...classes, ...designSystem.utilities.keys('static'), ...designSystem.utilities.keys('functional')]);

const samples = { '#': ['#123456'], 0: ['3px', '3', '0_1px_#123456'], '*': ['url(a.png)', 'inset_0_1px_#123456', 'calc(1px+2px)', 'serif'] };

/** What Tailwind sorts a class by before its name, or undefined when there is no such class. */
function findSortKey(name) {
  for (const candidate of designSystem.parseCandidate(name)) {
    const [rule] = designSystem.compileAstNodes(candidate);

    if (rule !== undefined) {
      const { order, count } = rule.propertySort;
      return `${order.join(',')}|${count}`;
    }
  }

  return undefined;
}

/** The comparison of Tailwind's compile.ts: the first property that differs, then the most properties. */
function compareSortKeys(left, right) {
  const [leftOrder, leftCount] = parseSortKey(left);
  const [rightOrder, rightCount] = parseSortKey(right);
  const index = leftOrder.findIndex((place, at) => place !== rightOrder[at]);
  const at = index < 0 ? leftOrder.length : index;
  const [first, second] = [leftOrder[at] ?? Infinity, rightOrder[at] ?? Infinity];
  return first === second ? rightCount - leftCount : first - second;
}

function parseSortKey(key) {
  const [order, count] = key.split('|');
  return [order === '' ? [] : order.split(',').map(Number), Number(count)];
}

const keys = new Map([...names].map((name) => [name, findSortKey(name)]).filter(([, key]) => key !== undefined));
const patterns = new Map();
const roots = new Map();

for (const [name, key] of keys) {
  const [candidate] = designSystem.parseCandidate(name);
  const root = (candidate.root ?? name).replace(/^-/, '');

  if (candidate.kind === 'static' || candidate.value === null) {
    patterns.set(name.replace(/^-/, ''), key);
  } else {
    const values = roots.get(root) ?? new Map();
    values.set(name.replace(/^-/, '').slice(root.length + 1), key);
    roots.set(root, values);
  }
}

// Some have no value in that list, such as start-4 and transform-[scaleX(2)].
for (const root of designSystem.utilities.keys('functional').filter((name) => !name.startsWith('-') && !roots.has(name))) {
  const key = findSortKey(`${root}-4`);
  roots.set(root, new Map(key === undefined ? [] : [['4', key]]));
}

for (const [root, values] of roots) {
  const isDigit = (value) => /^\d/.test(value);
  const digits = findMostCommon([...values].filter(([value]) => isDigit(value)).map(([, key]) => key));
  const others = findMostCommon([...values].filter(([value]) => !isDigit(value)).map(([, key]) => key));
  add(`${root}-*`, others ?? digits);

  if (digits !== undefined && digits !== (others ?? digits)) {
    add(`${root}-0`, digits);
  }

  for (const [value, key] of values) {
    if (key !== findKey(`${root}-${value}`)) {
      patterns.set(`${root}-${value}`, key);
    }
  }

  // Tailwind takes a value that it cannot tell for a color, so a sample that ends up there says nothing.
  const color = findSortKey(`${root}-red-500`) === undefined ? undefined : findSortKey(`${root}-[#123456]`);

  for (const [kind, contents] of Object.entries(samples)) {
    const found = kind === '*' && color === undefined ? [findSortKey(`${root}-[serif]`)] : contents.map((content) => findSortKey(`${root}-[${content}]`));
    const key = kind === '#' ? found[0] : (found.find((other) => other !== undefined && other !== color) ?? found[0]);

    if (key !== undefined) {
      add(`${root}-[${kind}]`, key);
    }
  }
}

// A modifier that adds a property changes the place. The one of a fraction (w-1/2) and of most colors does not.
const modified = Map.groupBy(
  [...keys.keys(), ...[...roots.keys()].flatMap((root) => Object.values(samples).flat().map((content) => `${root}-[${content}]`))]
    .map((name) => ({ name, key: findSortKey(`${name}/50`) ?? findSortKey(`${name}/6`), pattern: findPattern(name) }))
    .filter(({ key, pattern }) => key !== undefined && pattern !== undefined),
  ({ pattern }) => pattern,
);

for (const [pattern, entries] of modified) {
  const common = findMostCommon(entries.map(({ key }) => key));

  if (common !== patterns.get(pattern)) {
    patterns.set(`${pattern}/`, common);
  }

  for (const { name, key } of entries.filter((entry) => entry.key !== common)) {
    const kind = Object.keys(samples).find((other) => samples[other].some((content) => name.endsWith(`-[${content}]`)));
    patterns.set(`${kind === undefined ? name : name.replace(/\[.*/, `[${kind}]`)}/`, key);
  }
}

// A name that a wider pattern already puts in the right place is left out.
for (const [pattern, key] of [...patterns]) {
  if (!/[*0\]/]$/.test(pattern)) {
    patterns.delete(pattern);

    if (findKey(pattern) !== key || patterns.has(`${pattern}/`)) {
      patterns.set(pattern, key);
    }
  }
}

// The type hints of Tailwind. Every other one counts as none.
const hints = [
  'absolute-size', 'angle', 'bg-size', 'color', 'family-name', 'generic-name', 'image', 'length', 'line-width', 'number', 'percentage',
  'position', 'relative-size', 'size', 'url', 'vector',
];
const variables = new Map();
const variableProperties = new Map();
const commonProperties = new Map();
const variableNames = [];

for (const root of new Set(designSystem.utilities.keys('functional').map((name) => name.replace(/^-/, '')))) {
  for (const modifiers of [[''], ['/50', '/6']]) {
    for (const hint of ['', ...hints]) {
      const names = modifiers.map((modifier) => `${root}-(${hint === '' ? '' : `${hint}:`}--name)${modifier}`);
      const name = names.find((other) => findSortKey(other) !== undefined);

      if (name !== undefined) {
        const suffix = modifiers[0] === '' ? '' : '/';

        const wider = findVariablePattern(root, hint, suffix);

        if (findKeyOf(wider) !== findSortKey(name) || findCommonProperties(wider) !== findProperties(name)) {
          const pattern = `${root}-(${hint === '' ? '*' : hint})${suffix}`;
          variables.set(pattern, findSortKey(name));
          variableProperties.set(pattern, findProperties(name));
          variableNames.push(name);
        } else if (hint === '') {
          variableNames.push(name);
        }
      }
    }
  }
}

const places = [...patterns, ...variables];
const sorted = [...new Set(places.map(([, key]) => key))].sort(compareSortKeys);
const lines = sorted.map((key) => places.filter(([, other]) => other === key).map(([pattern]) => pattern).join(' '));

for (const [name, key] of keys) {
  if (findKey(name.replace(/^-/, '')) !== key) {
    throw new Error(`The patterns put ${name} in the wrong place.`);
  }
}

const cases = sortClasses([...new Set([...patterns.keys()].flatMap((pattern) => findExamples(pattern, pickSome)))]);
const variableCases = sortClasses(variableNames);

writeFileSync(new URL('../../src/TwClass/Core/class-order.txt', import.meta.url), `${lines.join('\n')}\n`);
writeFileSync(new URL('order-cases.json', import.meta.url), `${JSON.stringify(cases, null, 1)}\n`);
writeFileSync(new URL('variable-cases.json', import.meta.url), `${JSON.stringify(variableCases, null, 1)}\n`);

// Some classes set other properties than the rest of their pattern, such as text-shadow-lg and the colors of text-shadow-*.
const properties = Map.groupBy(
  [
    ...[...patterns.keys()].flatMap((pattern) => {
      const common = findCommonProperties(pattern);
      const others = findExamples(pattern).map((name) => ({ name, names: findProperties(name) })).filter(({ names }) => names !== common);
      return [{ name: pattern, names: common }, ...others].filter(({ names }) => names !== undefined);
    }),
    ...[...variableProperties].map(([name, names]) => ({ name, names })),
  ],
  ({ names }) => names,
);
const groups = [...properties].map(([names, entries]) => JSON.stringify([names, entries.map(({ name }) => name).join(' ')]));
writeFileSync(new URL('class-properties.json', import.meta.url), `[\n${groups.join(',\n')}\n]\n`);
console.log(`${lines.length} places, ${places.length} patterns, ${cases.length + variableCases.length} cases`);

function sortClasses(names) {
  const order = new Map(designSystem.getClassOrder(names));
  return names.sort((left, right) => (order.get(left) < order.get(right) ? -1 : 1));
}

/** Finds the pattern for a class with a variable, as the library does. */
function findVariablePattern(root, hint, suffix) {
  const find = (end) => [`${root}-(${hint})${end}`, `${root}-(*)${end}`].find((name) => variables.has(name)) ?? findWiderPattern(root, end);
  return (suffix === '' ? undefined : find(suffix)) ?? find('');
}

function findWiderPattern(root, suffix) {
  for (let prefix = `${root}-`; prefix !== ''; prefix = prefix.slice(0, prefix.lastIndexOf('-', prefix.length - 2) + 1)) {
    if (patterns.has(`${prefix}*${suffix}`)) {
      return `${prefix}*${suffix}`;
    }
  }

  return undefined;
}

function findKeyOf(pattern) {
  return variables.get(pattern) ?? patterns.get(pattern);
}

/** The properties of most classes of a pattern. */
function findCommonProperties(pattern) {
  if (!commonProperties.has(pattern)) {
    const names = variableProperties.get(pattern) ?? (patterns.has(pattern) ? findMostCommon(findExamples(pattern).map(findProperties)) : undefined);
    commonProperties.set(pattern, names);
  }

  return commonProperties.get(pattern);
}

function add(pattern, key) {
  // A pattern that says the same as a wider one is left out.
  if (key !== undefined && key !== patterns.get(pattern.replace(/(?:0|\[.\])$/, '*'))) {
    patterns.set(pattern, key);
  }
}

function findMostCommon(all) {
  const counts = Map.groupBy(all, (key) => key);
  return [...counts].sort(([, left], [, right]) => right.length - left.length)[0]?.[0];
}

/** Finds the place of a class without a modifier, as the library does. */
function findKey(name) {
  return patterns.get(findPattern(name));
}

/** The classes that Tailwind has for a pattern, and some with arbitrary values. */
function findExamples(pattern, pick = (names) => names) {
  const hasModifier = pattern.endsWith('/');
  const plain = hasModifier ? pattern.slice(0, -1) : pattern;
  const [, prefix, kind] = /^(.*-)(\*|0|\[.\])$/.exec(plain) ?? [];
  const names =
    prefix === undefined ? [plain, `-${plain}`]
    : kind.startsWith('[') ? samples[kind[1]].map((content) => `${prefix}[${content}]`)
    : [...keys.keys()].filter((name) => name.replace(/^-/, '').startsWith(prefix) && findPattern(name.replace(/^-/, '')) === plain);
  const known = pick(names.filter((name) => findSortKey(name) === findKey(plain)));
  return hasModifier ? known.flatMap((name) => [`${name}/50`, `${name}/6`]).filter((name) => findSortKey(name) === patterns.get(pattern)) : known;
}

function pickSome(names) {
  return names.length > 4 ? [names[0], names[Math.floor(names.length / 2)], names.at(-1)] : names;
}

/** The properties that a class sets, each on the element or selector that it is for. Shorthands become the properties they stand for. */
function findProperties(name) {
  const [rule] = designSystem.parseCandidate(name).map((candidate) => designSystem.compileAstNodes(candidate)[0]).filter((found) => found !== undefined);
  const found = new Set();
  visit(rule.node.nodes, '');
  return [...found].sort().join(' ');

  function visit(nodes, scope) {
    for (const node of nodes) {
      // --tw-sort only tells Tailwind where the class goes.
      if (node.kind === 'declaration' && node.value !== undefined && node.property !== '--tw-sort') {
        expand(node.property).forEach((property) => found.add(scope + property));
      } else if (node.kind === 'rule') {
        visit(node.nodes, `${scope}${node.selector.replaceAll(' ', '')}|`);
      } else if (node.kind === 'at-rule' && node.name !== '@property') {
        // What is inside @supports replaces a simpler value of the same property.
        visit(node.nodes, node.name === '@supports' ? scope : `${scope}${node.name}${node.params.replaceAll(' ', '')}|`);
      }
    }
  }
}

function expand(property) {
  const sides = { inline: ['left', 'right'], block: ['top', 'bottom'], 'block-start': ['top'], 'block-end': ['bottom'], '': ['top', 'right', 'bottom', 'left'] };
  const [, box, side = '', end = ''] =
    /^(margin|padding|scroll-margin|scroll-padding|inset|border(?=.*-(?:width|style|color)$))(?:-(inline|block|block-start|block-end))?(-width|-style|-color)?$/.exec(property) ?? [];

  if (box !== undefined) {
    return sides[side].map((name) => (box === 'inset' ? name : `${box}-${name}${end}`));
  }

  return {
    'border-radius': ['top-left', 'top-right', 'bottom-right', 'bottom-left'].map((corner) => `border-${corner}-radius`),
    flex: ['flex-grow', 'flex-shrink', 'flex-basis'],
    gap: ['row-gap', 'column-gap'],
    'grid-column': ['grid-column-start', 'grid-column-end'],
    'grid-row': ['grid-row-start', 'grid-row-end'],
    overflow: ['overflow-x', 'overflow-y'],
    'overscroll-behavior': ['overscroll-behavior-x', 'overscroll-behavior-y'],
    'place-content': ['align-content', 'justify-content'],
    'place-items': ['align-items', 'justify-items'],
    'place-self': ['align-self', 'justify-self'],
  }[property] ?? [property];
}

function findPattern(name) {
  if (patterns.has(name)) {
    return name;
  }

  const kind = Object.keys(samples).find((other) => samples[other].some((content) => name.endsWith(`-[${content}]`)));
  const plain = name.replace(/-\[.*/, '-');

  if (kind !== undefined && patterns.has(`${plain}[${kind}]`)) {
    return `${plain}[${kind}]`;
  }

  for (let dash = plain.lastIndexOf('-'); dash > 0; dash = plain.lastIndexOf('-', dash - 1)) {
    const prefix = plain.slice(0, dash + 1);
    const found = [...(/^\d/.test(plain.slice(dash + 1)) ? [`${prefix}0`] : []), `${prefix}*`].find((pattern) => patterns.has(pattern));

    if (found !== undefined) {
      return found;
    }
  }

  return undefined;
}
