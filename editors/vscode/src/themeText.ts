import { posix } from 'node:path';

/** The text of a theme in an AXAML file, and where it starts there. */
export interface ThemeText {
  text: string;
  start: number;
}

/** What stands at the caret in the text of a theme: the name of a variable or its value. */
export interface ThemeContext {
  /** The name of the variable, or undefined when the caret is in the name itself. */
  name: string | undefined;
  /** What stands before the caret and is replaced by a suggestion. */
  partial: string;
  /** How many characters after the caret belong to it too. */
  after: number;
}

const themePattern = /<[\w.-]+:Tw\.Theme\s*>([^<]*)|\s[\w.-]+:Tw\.Theme\s*=\s*(?:"([^"<]*)|'([^'<]*))/dg;

/**
 * Finds each tw:Tw.Theme in an AXAML file, also while it is not finished. The Visual Studio extension has the same logic
 * in ThemeText.cs; class-list/theme-context-cases.json tests both.
 */
export function findThemes(axaml: string): ThemeText[] {
  return [...blank(axaml).matchAll(themePattern)]
    .map((match) => {
      const group = [1, 2, 3].find((index) => match[index] !== undefined)!;
      return { text: match[group], start: match.indices![group]![0] };
    })
    // The text of {x:Static ...} is somewhere else.
    .filter(({ text }) => !text.trimStart().startsWith('{'));
}

/** Finds the name or value at the caret, or undefined when the caret is not where one goes. */
export function findThemeContext(before: string, after: string): ThemeContext | undefined {
  const theme = findThemes(before).at(-1);

  if (theme === undefined || theme.start + theme.text.length !== before.length) {
    return undefined;
  }

  const text = theme.text.replace(/\/\*.*?\*\//gs, '');

  if (text.includes('/*')) {
    return undefined;
  }

  // The steps of an animation have no variables.
  if (text.split('{').length > text.split('}').length) {
    return undefined;
  }

  const declaration = text.slice(Math.max(text.lastIndexOf(';'), text.lastIndexOf('}')) + 1).trimStart();
  const colon = declaration.indexOf(':');
  const partial = colon < 0 ? declaration : declaration.slice(colon + 1).trimStart();

  // A list only helps with the first word: the numbers in rgb(1 2 3) are free text.
  if (/\s/.test(partial)) {
    return undefined;
  }

  const rest = (colon < 0 ? /^[\w*-]*/ : /^[^\s;"'<]*/).exec(after)![0];
  return { name: colon < 0 ? undefined : declaration.slice(0, colon).trim(), partial, after: rest.length };
}

/**
 * Of the files that have a theme, the one that is closest to a file: it shares the most folders with it. The theme is in
 * App.axaml, and a solution can have several apps.
 */
export function findClosest(file: string, candidates: readonly string[]): string | undefined {
  const folders = posix.dirname(file).split('/');
  const shared = (candidate: string) => {
    const other = posix.dirname(candidate).split('/');
    const end = folders.findIndex((folder, index) => folder !== other[index]);
    return end < 0 ? folders.length : end;
  };

  return [...candidates].sort().reduce<string | undefined>((best, next) => (best === undefined || shared(next) > shared(best) ? next : best), undefined);
}

/** Puts spaces in the place of comments, CDATA marks and line breaks such as &#10;, so that all other text stays where it is. */
function blank(axaml: string): string {
  return axaml.replace(/<!--.*?(?:-->|$)|<!\[CDATA\[|\]\]>|&#(?:9|10|13|32|x0*(?:9|a|d|20));/gis, (text) => ' '.repeat(text.length));
}
