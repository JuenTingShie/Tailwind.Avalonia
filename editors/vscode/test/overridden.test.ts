import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { applyTheme, type ClassList } from '../src/classList.ts';
import { readOrder } from '../src/classOrder.ts';
import { findOverriddenClasses } from '../src/overriddenClasses.ts';
import { parseTheme } from '../src/themeVariables.ts';

interface OverriddenCase {
  classes: string;
  theme?: string;
  expected: string[];
}

const readText = (path: string) => readFileSync(new URL(`../../${path}`, import.meta.url), 'utf8');
const readJson = (name: string) => JSON.parse(readText(`class-list/${name}`));
const list: ClassList = readJson('classes.json');
const order = readOrder(readText('../src/TwClass/Core/class-order.txt'), readJson('variant-order.json'), list.colors, readJson('class-properties.json'));
const cases: OverriddenCase[] = readJson('overridden-cases.json');

for (const { classes, theme = '', expected } of cases) {
  test(`overridden: ${classes}${theme === '' ? '' : ` with ${theme}`}`, () => {
    assert.deepEqual(find(`<Border tw:Tw.Class="${classes}" />`, theme).map(({ message }) => message), expected);
  });
}

test('overridden: marks the class where it is written', () => {
  const axaml = `<A tw:Tw.Class='pt-2 p-2\r\n  p-4' /><!-- <A tw:Tw.Class="p-4 p-2" /> --><B tw:Tw.Class="[&amp;:hover]:p-2 [&amp;:hover]:p-4" />`;
  assert.deepEqual(find(axaml, '').map(({ start, length }) => axaml.slice(start, start + length)), ['p-2', '[&amp;:hover]:p-2']);
  assert.equal(find(axaml, '')[0].start, axaml.indexOf(' p-2') + 1);
});

function find(axaml: string, theme: string) {
  const { variables } = parseTheme(list, theme);
  return findOverriddenClasses(order, { variables, list: applyTheme(list, variables) }, axaml);
}
