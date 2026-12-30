import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { applyTheme, type ClassList } from '../src/classList.ts';
import { readOrder } from '../src/classOrder.ts';
import { findColors } from '../src/colorFinder.ts';
import { findPlainColors, replaceColor } from '../src/colorPicker.ts';
import { parseTheme } from '../src/themeVariables.ts';

const readText = (path: string) => readFileSync(new URL(`../../${path}`, import.meta.url), 'utf8');
const readJson = (name: string) => JSON.parse(readText(`class-list/${name}`));
const list: ClassList = readJson('classes.json');
const order = readOrder(readText('../src/TwClass/Core/class-order.txt'), readJson('variant-order.json'), list.colors, readJson('class-properties.json'));
const theme = '--color-brand: #0af; --color-t-odd: #0af;';
const { variables, source } = parseTheme(list, theme);

for (const [before, after] of [
  ['bg-red-500', 'bg-[#123456]'],
  ['bg-brand', 'bg-[#123456]'],
  ['bg-transparent', 'bg-[#123456]'],
  ['bg-red-500/50', 'bg-[#123456]'],
  ['bg-[#0af]', 'bg-[#123456]'],
  ['bg-[#0af]/50', 'bg-[#123456]'],
  ['bg-[rgb(255_0_0/50%)]', 'bg-[#123456]'],
  ['hover:bg-brand!', 'hover:bg-[#123456]!'],
  ['[&amp;:hover]:bg-[red]', '[&amp;:hover]:bg-[#123456]'],
  ['data-[a-[b]]:bg-red-500', 'data-[a-[b]]:bg-[#123456]'],
  ['border-t-red-500', 'border-t-[#123456]'],
  ['border-t-odd', 'border-[#123456]'],
  ['bg-(--color-brand)', 'bg-[#123456]'],
  ['border-t-[var(--color-brand)]/50', 'border-t-[#123456]'],
  ['shadow-(color:--color-brand)', 'shadow-[#123456]'],
  ['text-shadow-white', 'text-shadow-[#123456]'],
  ['mask-b-from-black', 'mask-b-from-[#123456]'],
]) {
  test(`picker: ${before} becomes ${after}`, () => {
    assert.equal(pick(`<Border Tag="#0af" tw:Tw.Class="p-4 ${before} flex" />`, 1, '#123456'), `<Border Tag="#0af" tw:Tw.Class="p-4 ${after} flex" />`);
  });
}

test('picker: a class has the alpha last', () => {
  assert.equal(pick('<A tw:Tw.Class="bg-brand" />', 0, '#12345680'), '<A tw:Tw.Class="bg-[#12345680]" />');
});

test('picker: a theme value has the alpha last, and only that variable changes', () => {
  const axaml = (value: string) => `<tw:Tw.Theme>--color-brand: #0af; --color-other: ${value};</tw:Tw.Theme>`;
  assert.equal(pick(axaml('var(--color-brand)'), 1, '#12345680'), axaml('#12345680'));
});

test('picker: other colors have the alpha first', () => {
  assert.equal(pick('<A Background="#0af" />', 0, '#12345680'), '<A Background="#80123456" />');
  assert.equal(pick('<A Background="#80ff0000" />', 0, '#123456'), '<A Background="#123456" />');
});

test('picker: finds the colors outside classes and themes', () => {
  const axaml = '<A Background="#80FF0000" Fill="#8f00" B="#0af"\r\n C="rgb(255, 0, 0)" D="{Binding #add.Text}" E="#12345" F="&#10;#fff"><Color>#ABCDEF</Color></A>';
  assert.deepEqual(findPlainColors(order, axaml).map(({ start, length, color }) => `${axaml.slice(start, start + length)} ${color}`), [
    '#80FF0000 #ff000080', '#8f00 #ff000088', '#0af #00aaff', 'rgb(255, 0, 0) #ff0000', '#ABCDEF #abcdef',
  ]);
  assert.deepEqual(findPlainColors(order, '<A tw:Tw.Class="bg-[rgb(255,0,0)]"><tw:Tw.Theme>--color-a: #0af;</tw:Tw.Theme></A>'), []);
});

/** Picks a color for one of the colors in the file, from the start of the file. */
function pick(axaml: string, index: number, color: string): string {
  const colors = [...findColors(order, { variables, source, list: applyTheme(list, variables) }, axaml), ...findPlainColors(order, axaml)];
  const found = colors.sort((one, other) => one.start - other.start)[index];
  return axaml.slice(0, found.start) + replaceColor(order, variables, axaml, found, color) + axaml.slice(found.start + found.length);
}
