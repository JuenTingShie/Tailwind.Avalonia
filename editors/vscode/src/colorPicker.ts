import { indexOutsideBrackets } from './classContext.ts';
import type { OrderData } from './classOrder.ts';
import { findClassLists, parseClass } from './classSorter.ts';
import type { FoundColor } from './colorFinder.ts';
import { parseColor } from './themeColor.ts';
import { findThemes } from './themeText.ts';
import { namespacesOf, type ThemeVariables } from './themeVariables.ts';

/** A color as Avalonia writes it, at the start of an attribute, of the content of a tag or of a word: #0af, #80ff0000 or rgb(255, 0, 0). */
const plainColor = /(?<=['"\s>])#(?:[\da-f]{8}|[\da-f]{6}|[\da-f]{3,4})(?![\w.-])|\b(?:rgb|hsl)a?\([\d\s,.%]*\)/gi;

/**
 * Finds the colors outside tw:Tw.Class and tw:Tw.Theme, such as Background="#0af". VS Code marks them in files without a
 * color provider, but reads the alpha of #80ff0000 from the end.
 */
export function findPlainColors(data: OrderData, axaml: string): FoundColor[] {
  const own = [...findClassLists(axaml), ...findThemes(axaml)];

  return [...axaml.matchAll(plainColor)].flatMap(({ 0: text, index }) => {
    const color = parseColor(text.startsWith('#') ? moveAlpha(text) : text, data.colors);
    return color === undefined || own.some(({ start, text: { length } }) => index >= start && index < start + length)
      ? []
      : [{ start: index, length: text.length, color }];
  });
}

/**
 * Writes the color that the user picked for a color in the file. A class or variable that named another color gets this one,
 * because whoever picks a color wants something else than the theme.
 *
 * @param color The new color as #rrggbb or #rrggbbaa.
 */
export function replaceColor(data: OrderData, theme: ThemeVariables, axaml: string, { start, length }: { start: number; length: number }, color: string): string {
  const text = axaml.slice(start, start + length);
  const isIn = (part: { start: number; text: string }) => start >= part.start && start + length <= part.start + part.text.length;

  if (findThemes(axaml).some(isIn)) {
    return color;
  }

  if (!findClassLists(axaml).some(isIn)) {
    return toAvalonia(color);
  }

  const { utility, isImportant } = parseClass(data, theme, text);
  const end = isImportant ? '!' : '';
  const prefix = findColorPrefix(theme, utility);
  return `${text.slice(0, text.length - utility.length - end.length)}${prefix}[${color}]${end}`;
}

/** The part before the color: bg- in bg-red-500/50, and border-t- in border-t-[#0af] or border-t-(--name). */
function findColorPrefix(theme: ThemeVariables, utility: string): string {
  const bracket = utility.search(/-[[(]/);
  const slash = indexOutsideBrackets(utility, '/');
  const plain = slash < 0 ? utility : utility.slice(0, slash);

  if (bracket > 0 && /[)\]]$/.test(plain)) {
    return plain.slice(0, bracket + 1);
  }

  // The color is the shortest end that is one: brand in border-t-brand, unless only t-brand is a color.
  for (let dash = plain.lastIndexOf('-'); dash > 0; dash = plain.lastIndexOf('-', dash - 1)) {
    const name = plain.slice(dash + 1);

    if (name === 'transparent' || namespacesOf(plain.slice(0, dash)).some(([prefix, hint]) => hint === 'color' && theme.has(prefix + name))) {
      return plain.slice(0, dash + 1);
    }
  }

  return plain;
}

/** Avalonia has the alpha first: #aarrggbb. */
function toAvalonia(color: string): string {
  return color.length > '#rrggbb'.length ? `#${color.slice(7)}${color.slice(1, 7)}` : color;
}

/** Turns #aarrggbb or #argb into #rrggbbaa or #rgba, which CSS has. */
function moveAlpha(color: string): string {
  const size = color.length === '#argb'.length ? 1 : color.length === '#aarrggbb'.length ? 2 : 0;
  return `#${color.slice(1 + size)}${color.slice(1, 1 + size)}`;
}
