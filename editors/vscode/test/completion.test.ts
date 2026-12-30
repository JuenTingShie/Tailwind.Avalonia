import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { findClassContext, type ClassContext } from '../src/classContext.ts';
import { applyTheme, suggest, suggestForTheme, suggestVariables, type ClassList, type Suggestion } from '../src/classList.ts';
import { findThemeContext } from '../src/themeText.ts';
import { parseTheme, type ThemeVariables, type VariableSource } from '../src/themeVariables.ts';

interface ContextCase {
  name: string;
  before: string;
  after: string;
  expected: ClassContext | null;
}

type Entry = [text: string, detail: string, color?: string];

/** What a list of suggestions has. Without any entry here, it has to be empty. */
interface SuggestionCase {
  name: string;
  /** The text of Tw.Theme, or null when the app has none. */
  theme: string | null;
  /** The text up to the caret. Each of several has to give the same. */
  before: string | string[];
  after?: string;
  first?: Entry[];
  last?: Entry[];
  /** Entries somewhere in the list, in this order. */
  with?: Entry[];
  /** Texts that are not in the list. */
  without?: string[];
  /** The whole list. */
  all?: Entry[];
}

const read = (path: string) => JSON.parse(readFileSync(new URL(`../../class-list/${path}`, import.meta.url), 'utf8'));
const cases: ContextCase[] = read('context-cases.json');
const list: ClassList = read('classes.json');

for (const { name, before, after, expected } of cases) {
  test(`context: ${name}`, () => assert.deepEqual(findClassContext(before, after) ?? null, expected));
}

testSuggestions('class-suggestions.json', '<Border tw:Tw.Class="', '" />');
testSuggestions('variable-suggestions.json', '<Border tw:Tw.Class="', '" />');
testSuggestions('theme-suggestions.json', '<tw:Tw.Theme>', '</tw:Tw.Theme>');

/** Tests the cases of a file, whose text goes between a start and an end. */
function testSuggestions(file: string, start: string, end: string): void {
  for (const item of read(file) as SuggestionCase[]) {
    test(`${file}: ${item.name}`, () => {
      const { variables, source } = parseTheme(list, item.theme ?? undefined);
      const themed = applyTheme(list, variables);

      for (const before of [item.before].flat()) {
        check(suggestAt(themed, variables, source, start + before, (item.after ?? '') + end), item, before);
      }
    });
  }
}

/** The same steps as in extension.ts. */
function suggestAt(themed: ClassList, variables: ThemeVariables, source: VariableSource, before: string, after: string): Suggestion[] {
  const inClass = findClassContext(before, after);

  return inClass === undefined ? suggestForTheme(themed, findThemeContext(before, after)!, variables)
    : inClass.variable === undefined ? suggest(themed, inClass)
    : suggestVariables(themed, inClass, source);
}

function check(items: Suggestion[], { first = [], last = [], with: some = [], without = [], all }: SuggestionCase, before: string): void {
  const entries = items.map(({ text, detail, color }): Entry => (color === undefined ? [text, detail] : [text, detail, color]));
  const included = new Set(some.map(([text]) => text));

  if (all !== undefined || first.length + last.length + some.length === 0) {
    assert.deepEqual(entries, all ?? [], before);
  }

  assert.deepEqual(entries.slice(0, first.length), first, before);
  assert.deepEqual(entries.slice(entries.length - last.length), last, before);
  assert.deepEqual(entries.filter(([text]) => included.has(text)), some, before);
  assert.deepEqual(entries.filter(([text]) => without.includes(text)), [], before);

  // A variant and the name of a theme variable end in a colon, and the next list opens after them.
  assert.deepEqual(items.filter((item) => item.isOpen !== /: ?$/.test(item.text) || item.isVariant !== item.text.endsWith(':')), [], before);
}
