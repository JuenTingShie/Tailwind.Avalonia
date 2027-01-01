import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { addMathSpaces, foldMath, isOpenMath } from '../src/cssMath.ts';

// The results come from a browser. The library and the Visual Studio extension have the same cases.
const cases: { values: [string, string][]; open: string[]; wrong: string[]; spaces: [string, string][] } =
  JSON.parse(readFileSync(new URL('../../class-list/math-cases.json', import.meta.url), 'utf8'));

test('calculations have the results of a browser', () => {
  assert.deepEqual(cases.values.map(([text]) => [text, foldMath(text)]), cases.values);
});

test('calculations of a class get the spaces of Tailwind', () => {
  assert.deepEqual(cases.spaces.map(([name]) => [name, addMathSpaces(name)]), cases.spaces);
});

test('calculations that need a size stay', () => {
  assert.deepEqual(cases.open.map((text) => foldMath(text)), cases.open);

  // The type of one with em is known.
  assert.deepEqual(cases.open.filter((text) => !isOpenMath(text)), ['calc(1em + 2px)']);
});

test('wrong calculations stay', () => {
  assert.deepEqual(cases.wrong.map((text) => foldMath(text)), cases.wrong);
  assert.deepEqual(cases.wrong.filter(isOpenMath), []);
});

test('em needs a font size', () => {
  assert.equal(foldMath('calc(1em + 2px)', 20), '22px');
  assert.equal(foldMath('calc(1em * 1.5)', 20), '30px');
});
