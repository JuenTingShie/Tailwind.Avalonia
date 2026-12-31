import type { ClassList } from './classList.ts';
import { indexOutsideBrackets } from './classContext.ts';
import type { OrderData } from './classOrder.ts';
import { findClassLists, parseClass, splitClasses } from './classSorter.ts';
import { cssTypes } from './cssValue.ts';
import { parseColor } from './themeColor.ts';
import { findThemes } from './themeText.ts';
import { findOpacity, isColor, parseTheme, type ThemeVariables, type VariableSource } from './themeVariables.ts';
import { checkModifier, checkValue, readVariable, readVariableClass } from './variableClass.ts';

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
const colorDeclaration = /(?<=^|;)\s*(--[a-z]+(?:-\w+)+)\s*:\s*([^;]*[^;\s])/dg;

/**
 * Finds the colors in every tw:Tw.Class and tw:Tw.Theme of an AXAML file. The Visual Studio extension has the same logic in
 * ColorFinder.cs; color-cases.json and theme-color-cases.json in class-list test both.
 */
export function findColors(data: OrderData, theme: { variables: ThemeVariables; source: VariableSource; list: ClassList }, axaml: string): FoundColor[] {
  return [...findClassColors(data, theme, axaml), ...findThemeColors(data, theme.list, axaml)];
}

/** Finds color classes: bg-red-500, bg-red-500/50, bg-[#0af] and bg-(--color-brand). */
function findClassColors(data: OrderData, theme: { variables: ThemeVariables; source: VariableSource; list: ClassList }, axaml: string): FoundColor[] {
  const known = readColors(theme.list);

  return findClassLists(axaml).flatMap(({ start: listStart, text }) =>
    splitClasses(text).flatMap(({ raw, start }) => {
      const { utility, pattern } = parseClass(data, theme.variables, raw);
      const color = pattern === undefined ? undefined : findColor(known, theme.source, utility);
      return color === undefined ? [] : [{ start: listStart + start, length: raw.length, color }];
    }));
}

/** Finds the values of --color-* and of the other variables for colors. The color of var(--color-red-500) is the one that the variable has in the theme. */
function findThemeColors(data: OrderData, list: ClassList, axaml: string): FoundColor[] {
  return findThemes(axaml).flatMap(({ text, start }) => {
    const { variables } = parseTheme(list, text);
    const plain = text.replace(/\/\*.*?(?:\*\/|$)/gs, (comment) => ' '.repeat(comment.length));

    return [...plain.matchAll(colorDeclaration)].flatMap(({ 1: name, 2: value, indices }) => {
      if (!isColor(name) || name === '--default-ring-color') {
        return [];
      }

      const reference = /^var\(\s*(--[^\s]*)\s*\)$/.exec(value)?.[1];
      const color = reference === undefined ? parseColor(value, data.colors) : variables.get(reference);
      return typeof color === 'string' && color.startsWith('#') ? [{ start: start + indices![2]![0], length: value.length, color }] : [];
    });
  });
}

function findColor(known: ReadonlyMap<string, string>, theme: VariableSource, utility: string): string | undefined {
  const slash = indexOutsideBrackets(utility, '/');
  const plain = slash < 0 ? utility : utility.slice(0, slash);
  const color = known.get(plain) ?? findVariableColor(theme, plain) ?? findArbitraryColor(known, theme.colors, plain);
  const opacity = slash < 0 ? 1 : parseOpacity(theme, utility.slice(slash + 1));

  return color === undefined || opacity === undefined ? undefined : multiplyOpacity(color, opacity);
}

function findVariableColor(theme: VariableSource, name: string): string | undefined {
  const item = readVariableClass(theme.data, name);

  if (item === undefined || item === 'plain' || item.variable === undefined || item.use.accepts !== cssTypes.color || checkValue(theme, item).state !== 'valid') {
    return undefined;
  }

  const value = theme.find(item.variable);
  return typeof value === 'string' ? undefined : parseColor(value.text, theme.colors);
}

function findArbitraryColor(known: ReadonlyMap<string, string>, names: ReadonlyMap<string, string>, name: string): string | undefined {
  const [, root, value] = /^(.+?)-\[(?:color:)?(.*)\]$/s.exec(name) ?? [];

  // Every class that takes a color also takes transparent, whatever the theme has.
  return root !== undefined && known.has(`${root}-transparent`) ? parseColor(value.replaceAll('_', ' ').trim(), names) : undefined;
}

/** Reads the opacity after the slash, as the library does: 50, 2.5, [0.5], [50%] or (--name). */
function parseOpacity(theme: VariableSource, text: string): number | undefined {
  const { hint = '', variable } = readVariable(text) ?? { variable: findOpacity((name) => theme.names.includes(name), text) };

  if (variable !== undefined) {
    const value = theme.find(variable);
    return hint !== '' || typeof value === 'string' || checkModifier(theme, 'color', variable).state !== 'valid' ? undefined : parseFloat(value.text) / 100;
  }

  const [, whole, arbitrary, percent] = /^(?:((?:0|[1-9]\d*)(?:\.(?:5|[27]5))?)|\[(\d+|\d*\.\d+)(%)?\])$/.exec(text) ?? [];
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
