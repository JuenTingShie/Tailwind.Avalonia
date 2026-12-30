import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { applyTheme, type ClassList } from '../src/classList.ts';
import { readOrder } from '../src/classOrder.ts';
import { findColors } from '../src/colorFinder.ts';
import { parseTheme } from '../src/themeVariables.ts';

interface ColorCase {
  classes: string;
  theme?: string;
  /** The classes with a color, as they are written, and the color. */
  expected: string[];
}

const readText = (path: string) => readFileSync(new URL(`../../${path}`, import.meta.url), 'utf8');
const readJson = (name: string) => JSON.parse(readText(`class-list/${name}`));
const list: ClassList = readJson('classes.json');
const order = readOrder(readText('../src/TwClass/Core/class-order.txt'), readJson('variant-order.json'), list.colors, readJson('class-properties.json'));
const cases: ColorCase[] = readJson('color-cases.json');

for (const { classes, theme = '', expected } of cases) {
  test(`colors: ${classes}${theme === '' ? '' : ` with ${theme}`}`, () => {
    assert.deepEqual(find(`<Border tw:Tw.Class="${classes}" />`, theme), expected);
  });
}

for (const { theme, expected } of readJson('theme-color-cases.json') as { theme: string; expected: string[] }[]) {
  test(`theme colors: ${theme}`, () => {
    assert.deepEqual(find(`<Application>\r\n  <tw:Tw.Theme>${theme}</tw:Tw.Theme></Application>`, theme), expected);
  });
}

test('colors: finds the classes of every tw:Tw.Class', () => {
  const axaml = `<A tw:Tw.Class='bg-white\r\n  p-4' /><!-- <A tw:Tw.Class="bg-black" /> --><B Tag="bg-black" tw:Tw.Class="p-2 bg-black" />`;
  assert.deepEqual(find(axaml, ''), ['bg-white #ffffff', 'bg-black #000000']);
});

function find(axaml: string, theme: string): string[] {
  const { variables, source } = parseTheme(list, theme);
  return findColors(order, { variables, source, list: applyTheme(list, variables) }, axaml)
    .map(({ start, length, color }) => `${axaml.slice(start, start + length)} ${color}`);
}
