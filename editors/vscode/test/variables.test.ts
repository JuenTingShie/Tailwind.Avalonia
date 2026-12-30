import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import type { ClassList } from '../src/classList.ts';
import { parseTheme } from '../src/themeVariables.ts';
import { checkVariables, findVariableProblems } from '../src/variableClass.ts';

interface ProblemResults {
  cases: { name: string; theme: string; classes: string; problems: string[] }[];
  values: string[];
  /** For each class, a character for each value: ! when the class cannot have it, ? when it is not supported, or a dot. */
  answers: Record<string, string>;
}

const readJson = (name: string) => JSON.parse(readFileSync(new URL(`../../class-list/${name}`, import.meta.url), 'utf8'));
const list: ClassList = readJson('classes.json');
const { cases, values, answers }: ProblemResults = readJson('problem-results.json');
const signs = { valid: '.', unsupported: '?', wrong: '!', missing: '-' };

for (const { name, theme, classes, problems } of cases) {
  test(`variables: ${name}`, () => {
    assert.deepEqual(find(`<Border tw:Tw.Class="${classes.replaceAll('&', '&amp;')}" />`, theme).map(({ message }) => message), problems);
  });
}

test('variables: every class takes the same values as in the library', () => {
  const { source } = parseTheme(list, values.map((value, index) => `--v${index}: ${value};`).join(''));

  for (const [format, expected] of Object.entries(answers)) {
    const actual = values.map((_, index) => signs[checkVariables(source, format.replace('--v', `--v${index}`)).state]).join('');
    const different = values.filter((_, index) => actual[index] !== expected[index]);
    assert.equal(actual, expected, `${format} with ${different.join(' | ')}`);
  }
});

test('variables: marks the class where it is written', () => {
  const axaml = `<A tw:Tw.Class='p-4\r\n  [&amp;:hover]:bg-(--gone)' /><!-- <A tw:Tw.Class="bg-(--gone)" /> -->`;
  assert.deepEqual(find(axaml, '--color-a: red;').map(({ start, length }) => axaml.slice(start, start + length)), ['[&amp;:hover]:bg-(--gone)']);
});

test('variables: without a theme to read only the types are checked', () => {
  const axaml = '<A tw:Tw.Class="bg-(--gone) bg-red-500/(--gone) shadow-[0_0_4px_var(--gone)] bg-(--color-red-500) text-(--text-lg)" />';
  assert.deepEqual(find(axaml, undefined).map(({ message }) => message), [
    "Tw.Class cannot use the variable in 'text-(--text-lg)': '--text-lg' is a length, which the text color cannot be. Write text-(length:--text-lg) for the font size.",
  ]);
});

const find = (axaml: string, theme: string | undefined) => findVariableProblems(parseTheme(list, theme).source, axaml);
