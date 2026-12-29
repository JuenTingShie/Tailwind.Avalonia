import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { applyTheme, suggest, suggestForTheme, type ClassList } from '../src/classList.ts';
import { findClosest, findThemeContext, findThemes, type ThemeContext } from '../src/themeText.ts';
import { defaultsOf, parseTheme } from '../src/themeVariables.ts';

type Entry = [name: string, ...rest: unknown[]];

/** What the library makes of a theme, written by tools/TwClass.ClassList. */
interface ThemeResult {
  name: string;
  text: string;
  problems: [start: number, length: number, message: string][];
  changed: [name: string, value: string][];
  removed: string[];
  filter?: string;
  changedVariants: Entry[];
  removedVariants: string[];
  changedClasses: Entry[];
  removedClasses: string[];
}

const read = (path: string) => JSON.parse(readFileSync(new URL(`../../class-list/${path}`, import.meta.url), 'utf8'));
const list: ClassList = read('classes.json');
const results: ThemeResult[] = read('theme-results.json');
const contexts: { name: string; before: string; after: string; expected: (Omit<ThemeContext, 'name'> & { name: string | null }) | null }[] =
  read('theme-context-cases.json');

/** What differs between two lists of entries, as the tool writes it. */
function compare(before: Iterable<Entry>, after: Iterable<Entry>, isIncluded: (name: string) => boolean) {
  const [old, current] = [before, after].map((entries) => new Map([...entries].filter(([name]) => isIncluded(name)).map((entry) => [entry[0], entry])));
  const byName = ([one]: Entry, [other]: Entry) => (one < other ? -1 : 1);
  return {
    changed: [...current.values()].filter((entry) => JSON.stringify(old.get(entry[0])) !== JSON.stringify(entry)).sort(byName),
    removed: [...old.keys()].filter((name) => !current.has(name)).sort(),
  };
}

const sorted = (changed: Entry[], removed: string[]) => compare(removed.map((name): Entry => [name]), changed, () => true);

for (const result of results) {
  test(`theme: ${result.name}`, () => {
    const { variables, problems } = parseTheme(list, result.text);
    assert.deepEqual(problems.map(({ start, length, message }) => [start, length, message]), result.problems);

    const texts = (values: Iterable<[string, number | string]>) =>
      [...values].map(([name, value]): Entry => [name, typeof value === 'string' ? value : String(Math.round(value * 100) / 100)]);
    assert.deepEqual(compare(texts(defaultsOf(list)), texts(variables), () => true), sorted(result.changed, result.removed));

    if (result.filter !== undefined) {
      const filter = new RegExp(result.filter);
      const themed = applyTheme(list, variables);
      assert.deepEqual(compare(list.variants, themed.variants, (name) => filter.test(name)), sorted(result.changedVariants, result.removedVariants));
      assert.deepEqual(compare(list.classes, themed.classes, (name) => filter.test(name)), sorted(result.changedClasses, result.removedClasses));
    }
  });
}

test('the default theme changes nothing', () => assert.deepEqual(applyTheme(list, defaultsOf(list)), list));

for (const { name, before, after, expected } of contexts) {
  test(`theme context: ${name}`, () => {
    const context = findThemeContext(before, after);
    assert.deepEqual(context === undefined ? null : { ...context, name: context.name ?? null }, expected);
  });
}

test('finds the text of each theme where it is', () => {
  const axaml = `<!-- <tw:Tw.Theme>a</tw:Tw.Theme> -->\r\n<Application a:Tw.Theme="--spacing: 1px;">\r\n<tw:Tw.Theme>\r\n--spacing:<!-- b --> 2px;</tw:Tw.Theme>`;
  const themes = findThemes(axaml);
  assert.deepEqual(themes.map(({ text }) => text.trim().replace(/\s+/g, ' ')), ['--spacing: 1px;', '--spacing: 2px;']);
  assert.ok(themes.every(({ text, start }) => axaml.startsWith(text.trim().slice(0, 10), start + text.search(/\S/))));
  assert.deepEqual(findThemes('<Application tw:Tw.Theme="{x:Static a:B.C}" />'), []);
});

test('takes the theme of the closest app', () => {
  const apps = ['/repo/two/App.axaml', '/repo/one/App.axaml'];
  assert.equal(findClosest('/repo/two/Views/Main.axaml', apps), '/repo/two/App.axaml');
  assert.equal(findClosest('/repo/one/App.axaml', apps), '/repo/one/App.axaml');
  assert.equal(findClosest('/repo/shared/Main.axaml', apps), '/repo/one/App.axaml');
  assert.equal(findClosest('/repo/one/App.axaml', []), undefined);
});

test('suggests classes and variants of the theme', () => {
  const { variables } = parseTheme(list, '--color-brand: #0af; --breakpoint-3xl: 120rem; --breakpoint-xs: 20rem;');
  const themed = applyTheme(list, variables);
  const items = suggest(themed, { variants: [], partial: '', after: 0 });
  assert.equal(items.find((item) => item.text === 'bg-brand')?.color, '#00aaff');
  const texts = items.map((item) => item.text);
  assert.deepEqual(texts.filter((text) => /^(xs|sm|2xl|3xl):$/.test(text)), ['xs:', 'sm:', '2xl:', '3xl:']);
  assert.ok(suggest(themed, { variants: ['3xl'], partial: '', after: 0 }).some((item) => item.text === 'p-4'));
});

test('suggests the variables of a theme and their values', () => {
  const { variables } = parseTheme(list, '--color-brand: #0af; --spacing-gutter: 24px;');
  const at = (name?: string) => suggestForTheme(list, { name, partial: '', after: 0 }, variables);
  const names = at();
  assert.deepEqual(names.slice(0, 5).map((item) => item.text), ['--spacing: ', '--breakpoint-', '--color-', '--container-', '--spacing-']);
  assert.equal(names.find((item) => item.text === '--breakpoint-md: ')?.detail, '48rem');
  assert.equal(names.find((item) => item.text === '--color-red-500: ')?.color, '#fb2c36');
  assert.ok(names.some((item) => item.text === '--color-*: '));

  assert.deepEqual(at('--color-*').map((item) => item.text), ['initial']);
  assert.deepEqual(at('--breakpoint-md').slice(0, 2).map((item) => item.text), ['48rem', 'initial']);
  assert.equal(at('--color-accent').find((item) => item.text === 'var(--color-brand)')?.color, '#00aaff');
  assert.ok(at('--color-accent').some((item) => item.text === 'rebeccapurple'));
  assert.equal(at('--container-tile').find((item) => item.text === 'var(--spacing-gutter)')?.detail, '24px');
  assert.ok(!at('--container-tile').some((item) => item.color !== undefined));
});
