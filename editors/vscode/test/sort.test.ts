import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { readOrder } from '../src/classOrder.ts';
import { sortClasses, sortClassLists, type SortOptions } from '../src/classSorter.ts';
import type { ClassList } from '../src/classList.ts';
import { parseTheme } from '../src/themeVariables.ts';

interface LayoutCase {
  name: string;
  before: string;
  after: string;
  theme?: string;
  maxLength?: number;
  indent?: string;
  lineBreak?: string;
}

const readText = (path: string) => readFileSync(new URL(`../../${path}`, import.meta.url), 'utf8');
const list: ClassList = JSON.parse(readText('class-list/classes.json'));
const order = readOrder(readText('../src/TwClass/Core/class-order.txt'), JSON.parse(readText('class-list/variant-order.json')), list.colors, []);
const utilities: string[] = JSON.parse(readText('class-list/order-cases.json'));
const withVariables: string[] = JSON.parse(readText('class-list/variable-cases.json'));
const lists: string[] = JSON.parse(readText('class-list/sort-cases.json'));
const layouts: LayoutCase[] = JSON.parse(readText('class-list/sort-layout-cases.json'));
const { variables } = parseTheme(list, '');

/** The same classes in other orders: turned around, and by name. */
const shuffle = (classes: string[]) => [[...classes].reverse(), [...classes].sort(), classes];

test('sort: the order of all classes is the one of Tailwind', () => {
  for (const expected of [utilities, withVariables]) {
    for (const written of shuffle(expected)) {
      assert.deepEqual(sortClasses(order, variables, written).join(' ').split(' '), expected);
    }
  }
});

test('sort: the order with variants is the one of Tailwind', () => {
  for (const expected of lists) {
    for (const written of shuffle(expected.split(' '))) {
      assert.equal(sortClasses(order, variables, written).join(' '), expected);
    }
  }
});

for (const { name, before, after, theme = '', maxLength = 100, indent = '    ', lineBreak = '\n' } of layouts) {
  test(`sort: ${name}`, () => {
    const options = { maxLength, indent, lineBreak };
    assert.equal(sort(before, theme, options), after);
    assert.equal(sort(after, theme, options), after, 'sorting again changes nothing');
  });
}

test('sort: a range only sorts the classes that it touches', () => {
  const axaml = '<A tw:Tw.Class="p-4 flex" /><B tw:Tw.Class="p-4 flex" />';
  const options = { maxLength: 100, indent: '    ', lineBreak: '\n' };
  const start = axaml.indexOf('<B');
  assert.deepEqual(sortClassLists(order, variables, axaml, options, { start, end: axaml.length }), [{ start: axaml.lastIndexOf('p-4'), length: 8, text: 'flex p-4' }]);
});

function sort(axaml: string, theme: string, options: SortOptions): string {
  return sortClassLists(order, parseTheme(list, theme).variables, axaml, options)
    .reverse()
    .reduce((text, change) => text.slice(0, change.start) + change.text + text.slice(change.start + change.length), axaml);
}
