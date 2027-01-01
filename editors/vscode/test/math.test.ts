import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { addMathSpaces, foldMath, isOpenMath } from '../src/cssMath.ts';

// The results come from a browser. The library and the Visual Studio extension have the same cases.
const cases: { values: [string, string][]; sized: string[]; percentages: string[]; open: string[]; wrong: string[]; spaces: [string, string][] } =
  JSON.parse(readFileSync(new URL('../../class-list/math-cases.json', import.meta.url), 'utf8'));

test('calculations have the results of a browser', () => {
  assert.deepEqual(cases.values.map(([text]) => [text, foldMath(text)]), cases.values);
});

test('calculations of a class get the spaces of Tailwind', () => {
  assert.deepEqual(cases.spaces.map(([name]) => [name, addMathSpaces(name)]), cases.spaces);
});

test('calculations that need a size stay', () => {
  const all = [...cases.sized, ...cases.percentages, ...cases.open];
  assert.deepEqual(all.map((text) => foldMath(text)), all);

  // The library finds the sizes, but only some classes know what a percentage is a part of.
  assert.deepEqual(all.filter((text) => isOpenMath(text)), [...cases.percentages, ...cases.open]);
  assert.deepEqual(all.filter((text) => isOpenMath(text, true)), cases.open);
});

test('wrong calculations stay', () => {
  assert.deepEqual(cases.wrong.map((text) => foldMath(text)), cases.wrong);
  assert.deepEqual(cases.wrong.filter((text) => isOpenMath(text) || isOpenMath(text, true)), []);
});

test('em needs a font size', () => {
  assert.equal(foldMath('calc(1em + 2px)', 20), '22px');
  assert.equal(foldMath('calc(1em * 1.5)', 20), '30px');
});
