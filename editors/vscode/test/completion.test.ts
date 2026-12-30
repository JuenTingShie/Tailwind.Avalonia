import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { findClassContext, type ClassContext } from '../src/classContext.ts';
import { suggest, suggestVariables, type ClassList } from '../src/classList.ts';
import { parseTheme } from '../src/themeVariables.ts';

interface ContextCase {
  name: string;
  before: string;
  after: string;
  expected: ClassContext | null;
}

/** The start and the end of the list, and names that are not in it. */
interface VariableCase {
  name: string;
  theme: string | null;
  before: string;
  after: string;
  first: string[][];
  last: string[][];
  without: string[];
}

const read = (path: string) => JSON.parse(readFileSync(new URL(path, import.meta.url), 'utf8'));
const cases: ContextCase[] = read('../../class-list/context-cases.json');
const variableCases: VariableCase[] = read('../../class-list/variable-suggestions.json');
const list: ClassList = read('../../class-list/classes.json');
const suggestAfter = (...variants: string[]) => suggest(list, { variants, partial: '', after: 0 });

for (const { name, before, after, expected } of cases) {
  test(`context: ${name}`, () => assert.deepEqual(findClassContext(before, after) ?? null, expected));
}

for (const { name, theme, before, after, first, last, without } of variableCases) {
  test(`variables: ${name}`, () => {
    const context = findClassContext(`<Border tw:Tw.Class="${before}`, `${after}" />`)!;
    const items = suggestVariables(list, context, parseTheme(list, theme ?? undefined).source);
    const entries = items.map(({ text, detail, color }) => (color === undefined ? [text, detail] : [text, detail, color]));

    assert.deepEqual(entries.slice(0, first.length), first);
    assert.deepEqual(entries.slice(entries.length - last.length), last);
    assert.deepEqual(entries.filter(([text]) => without.includes(text)), []);
    assert.ok(first.length > 0 || entries.length === 0);
  });
}

test('suggests classes with their properties and colors', () => {
  const items = suggestAfter();
  assert.equal(items.find((item) => item.text === 'p-4')?.detail, 'Padding=16');
  assert.equal(items.find((item) => item.text === 'bg-red-500')?.color, '#fb2c36');
  assert.equal(items.find((item) => item.text === 'font-black')?.color, undefined);
  assert.ok(items.some((item) => item.text === 'hover:' && item.isVariant));
});

test('suggests classes and the remaining variants after a variant', () => {
  const texts = suggestAfter('hover').map((item) => item.text);
  assert.ok(texts.includes('bg-red-500'));
  assert.ok(texts.includes('focus:'));
  assert.ok(!texts.includes('hover:'));
});

test('suggests only text colors after placeholder', () => {
  const items = suggestAfter('hover', 'placeholder');
  assert.ok(items.some((item) => item.text === 'text-red-500'));
  assert.ok(items.every((item) => item.text.startsWith('text-') && item.color !== undefined));
});

test('suggests classes after breakpoints, groups and other state variants', () => {
  for (const variant of ['focus-within', 'enabled', 'sm', 'md', '2xl', 'max-lg', 'min-xl', 'min-[600px]', 'max-[40rem]', 'group-hover', 'peer-checked/item']) {
    assert.ok(suggestAfter(variant, 'hover').some((item) => item.text === 'p-4'), variant);
  }

  assert.ok(suggestAfter().some((item) => item.text === 'md:' && item.isVariant));
  assert.ok(suggestAfter().some((item) => item.text === 'group' && !item.isVariant));
  assert.ok(suggestAfter().some((item) => item.text === '@container' && !item.isVariant));
});

test('suggests classes after variants with a free value and after longer combinations', () => {
  for (const variant of [
    'data-active', 'data-[size=large]', 'nth-3', 'nth-last-of-type-[2n+1]', '[&:hover]', 'has-[Button]', 'has-checked', 'not-hover',
    'in-focus', 'not-min-[600px]', 'group-data-active/item', 'group-[.active]/item', 'group-has-checked', 'group-aria-selected', 'not-group-hover/item', '*',
    '@md', '@max-md/item', '@[475px]', '@min-[475px]/item', 'not-@md', 'not-@max-[475px]',
  ]) {
    assert.ok(suggestAfter(variant, 'hover').some((item) => item.text === 'p-4'), variant);
  }
});

test('suggests nothing after an unknown variant or after placeholder and another variant', () => {
  assert.deepEqual(suggestAfter('3xl'), []);
  assert.deepEqual(suggestAfter('hover/item'), []);
  assert.deepEqual(suggestAfter('in-md'), []);
  assert.deepEqual(suggestAfter('@foo'), []);
  assert.deepEqual(suggestAfter('nth-odd'), []);
  assert.deepEqual(suggestAfter('group-has-print'), []);
  assert.deepEqual(suggestAfter('placeholder', 'hover'), []);
});
