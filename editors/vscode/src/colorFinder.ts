import type { ClassList } from './classList.ts';
import { indexOfModifier, type OrderData } from './classOrder.ts';
import { findClassLists, parseClass, splitClasses } from './classSorter.ts';
import { parseColor } from './themeColor.ts';
import { findThemes } from './themeText.ts';
import { parseTheme, type ThemeVariables } from './themeVariables.ts';

/** A color, and where the class or the value with it stands in the file. */
export interface FoundColor {
  start: number;
  length: number;
  /** The color as #rrggbb or #rrggbbaa. */
  color: string;
}

/** By list, because there are thousands of classes and this runs for each key. */
const knownColors = new WeakMap<ClassList, ReadonlyMap<string, string>>();

/** A color variable in the text of a theme without comments. */
const colorDeclaration = /(?<=^|;)\s*--color(?:-\w+)+\s*:\s*([^;]*[^;\s])/dg;

/**
 * Finds the colors in every tw:Tw.Class and tw:Tw.Theme of an AXAML file. The Visual Studio extension has the same logic in
 * ColorFinder.cs; color-cases.json and theme-color-cases.json in class-list test both.
 */
export function findColors(data: OrderData, theme: { variables: ThemeVariables; list: ClassList }, axaml: string): FoundColor[] {
  return [...findClassColors(data, theme, axaml), ...findThemeColors(data, theme.list, axaml)];
}

/** Finds color classes: bg-red-500, bg-red-500/50 and bg-[#0af]. */
function findClassColors(data: OrderData, theme: { variables: ThemeVariables; list: ClassList }, axaml: string): FoundColor[] {
  const known = readColors(theme.list);

  return findClassLists(axaml).flatMap(({ start: listStart, text }) =>
    splitClasses(text).flatMap(({ raw, start }) => {
      const { utility, pattern } = parseClass(data, theme.variables, raw);
      const color = pattern === undefined ? undefined : findColor(known, data.colors, utility);
      return color === undefined ? [] : [{ start: listStart + start, length: raw.length, color }];
    }));
}

/** Finds the values of --color-*. The color of var(--color-red-500) is the one that the variable has in the theme. */
function findThemeColors(data: OrderData, list: ClassList, axaml: string): FoundColor[] {
  return findThemes(axaml).flatMap(({ text, start }) => {
    const { variables } = parseTheme(list, text);
    const plain = text.replace(/\/\*.*?(?:\*\/|$)/gs, (comment) => ' '.repeat(comment.length));

    return [...plain.matchAll(colorDeclaration)].flatMap(({ 1: value, indices }) => {
      const reference = /^var\(\s*(--color-[^\s]*)\s*\)$/.exec(value)?.[1];
      const color = reference === undefined ? parseColor(value, data.colors) : variables.get(reference);
      return typeof color === 'string' ? [{ start: start + indices![1]![0], length: value.length, color }] : [];
    });
  });
}

function findColor(known: ReadonlyMap<string, string>, names: ReadonlyMap<string, string>, utility: string): string | undefined {
  const slash = indexOfModifier(utility);
  const plain = slash < 0 ? utility : utility.slice(0, slash);
  const color = known.get(plain) ?? findArbitraryColor(known, names, plain);
  const opacity = slash < 0 ? 1 : parseOpacity(utility.slice(slash + 1));

  return color === undefined || opacity === undefined ? undefined : multiplyOpacity(color, opacity);
}

function findArbitraryColor(known: ReadonlyMap<string, string>, names: ReadonlyMap<string, string>, name: string): string | undefined {
  const bracket = name.indexOf('-[');

  // Every class that takes a color also takes transparent, whatever the theme has.
  return bracket > 0 && name.endsWith(']') && known.has(`${name.slice(0, bracket)}-transparent`)
    ? parseColor(name.slice(bracket + 2, -1).replaceAll('_', ' ').trim(), names)
    : undefined;
}

/** Reads the opacity after the slash, as the library does: 50, [0.5] or [50%]. */
function parseOpacity(text: string): number | undefined {
  const [, whole, arbitrary, percent] = /^(?:(\d+)|\[(\d+|\d*\.\d+)(%)?\])$/.exec(text) ?? [];
  const value = whole === undefined && percent === undefined ? Number(arbitrary) : Number(whole ?? arbitrary) / 100;
  return value <= 1 ? value : undefined;
}

function multiplyOpacity(color: string, opacity: number): string {
  const alpha = Math.round(parseInt(color.slice(7) || 'ff', 16) * opacity);
  return color.slice(0, 7) + (alpha === 255 ? '' : alpha.toString(16).padStart(2, '0'));
}

function readColors(list: ClassList): ReadonlyMap<string, string> {
  let known = knownColors.get(list);

  if (known === undefined) {
    known = new Map(list.classes.flatMap(([name, , color]): [string, string][] => (color === undefined ? [] : [[name, color]])));
    knownColors.set(list, known);
  }

  return known;
}
