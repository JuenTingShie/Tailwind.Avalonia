import type { ClassList } from './classList.ts';
import { parseColor } from './themeColor.ts';

/** A mistake in the text of a theme, and which part of the text it is about. */
export interface ThemeProblem {
  message: string;
  start: number;
  length: number;
}

/** The variables of a theme by name: a length in pixels, or a color as #rrggbb or #rrggbbaa. */
export type ThemeVariables = ReadonlyMap<string, number | string>;

interface TextPart {
  text: string;
  start: number;
}

/** The namespaces that TwClass has. */
export const namespaces = ['--breakpoint-', '--color-', '--container-', '--spacing-'];

/** Tailwind's other variables, which have no effect yet. */
const unsupportedNamespaces = [
  '--font-', '--text-', '--tracking-', '--leading-', '--tab-size-', '--radius-', '--shadow-', '--inset-shadow-',
  '--drop-shadow-', '--text-shadow-', '--blur-', '--perspective-', '--zoom-', '--aspect-', '--ease-', '--animate-',
  '--default-',
];

const variableName = /^(?!.*--)[A-Za-z\d_-]+$/;
const isColor = (name: string) => name.startsWith('--color-');

/**
 * Reads the text of Tw.Theme on top of Tailwind's default theme. The library does the same in ThemeVariables.cs, and
 * class-list/theme-results.json has what it says for each theme in theme-cases.json.
 */
export function parseTheme(list: ClassList, css: string): { variables: ThemeVariables; problems: ThemeProblem[] } {
  const values = new Map(defaultsOf(list));
  const names = new Map(list.colors);
  const problems: ThemeProblem[] = [];
  const report = (message: string, { text, start }: TextPart) => problems.push({ message, start, length: text.length });

  // References are looked up at the end, so that they see the last value of a variable.
  const references = new Map<string, { target: string; part: TextPart }>();

  for (const declaration of splitDeclarations(css, report)) {
    const colon = declaration.text.indexOf(':');

    if (colon < 0) {
      report(`'${declaration.text}' has no colon between the name and the value.`, declaration);
      continue;
    }

    const name = trimPart(declaration.text.slice(0, colon), declaration.start);
    const mistake = findMistakeInName(name.text);

    if (mistake !== undefined) {
      report(mistake, name);
    } else {
      declare(name.text, trimPart(declaration.text.slice(colon + 1), declaration.start + colon + 1));
    }
  }

  for (const [name, { part }] of references) {
    const value = follow(name, part);

    if (value !== undefined) {
      values.set(name, value);
    }
  }

  return { variables: values, problems };

  function declare(name: string, part: TextPart): void {
    const value = part.text;
    const reference = /^var\(\s*(--[^\s]*)\s*\)$/.exec(value)?.[1];

    if (name.endsWith('*')) {
      if (value !== 'initial') {
        report(`'${name}' only takes the value initial, not '${value}'.`, part);
        return;
      }

      // As in Tailwind, --spacing-* also takes --spacing away.
      const start = name === '--*' ? '--' : name.slice(0, -2);

      for (const variables of [values, references]) {
        [...variables.keys()].filter((key) => key.startsWith(start)).forEach((key) => variables.delete(key));
      }
    } else if (value === 'initial') {
      values.delete(name);
      references.delete(name);
    } else if (reference !== undefined && variableName.test(reference.slice(2))) {
      references.set(name, { target: reference, part });
    } else {
      const parsed = isColor(name) ? parseColor(value, names) : parseLength(value);

      if (parsed !== undefined) {
        values.set(name, parsed);
        references.delete(name);
      } else if (value.includes('--') && value.includes(':')) {
        report(`'${name}' has no semicolon after its value.`, part);
      } else if (isColor(name)) {
        report(`'${value}' is not a color that '${name}' can have.`, part);
      } else {
        report(`'${value}' is not a length that '${name}' can have. Use px or rem.`, part);
      }
    }
  }

  function follow(name: string, part: TextPart): number | string | undefined {
    const visited = new Set([name]);
    let { target } = references.get(name)!;

    for (let next = references.get(target); next !== undefined; next = references.get(target)) {
      if (visited.has(target)) {
        report(`'${name}' refers to itself.`, part);
        return undefined;
      }

      visited.add(target);
      target = next.target;
    }

    const value = values.get(target);

    if (value === undefined) {
      report(`'${name}' refers to '${target}', which the theme does not have.`, part);
    } else if ((typeof value === 'string') !== isColor(name)) {
      report(`'${name}' refers to '${target}', which is ${typeof value === 'string' ? 'a color' : 'a length'}.`, part);
      return undefined;
    }

    return value;
  }
}

/** Tailwind's default theme. */
export function defaultsOf(list: ClassList): ThemeVariables {
  return new Map(list.theme.map(([name, , value]) => [name, isColor(name) ? value : Number(value)]));
}

function findMistakeInName(name: string): string | undefined {
  if (!name.startsWith('--')) {
    return `'${name}' does not start with '--'.`;
  }

  if (name === '--spacing' || name === '--*') {
    return undefined;
  }

  const namespace = namespaces.find((start) => name.startsWith(start));

  if (namespace !== undefined) {
    const rest = name.slice(namespace.length);
    return rest === '*' || variableName.test(rest.replace(/-\*$/, '')) ? undefined : `'${name}' is not a valid name.`;
  }

  return unsupportedNamespaces.some((start) => name.startsWith(start))
    ? `'${name}' is not supported yet.`
    : `'${name}' is not a theme variable of Tailwind.`;
}

function parseLength(value: string): number | undefined {
  const [, number, unit] = /^(\d+|\d*\.\d+)(px|rem)$/i.exec(value) ?? (value === '0' ? [value, value, 'px'] : []);
  const pixels = Number(number) * (unit?.toLowerCase() === 'rem' ? 16 : 1);
  return Number.isFinite(pixels) ? pixels : undefined;
}

function splitDeclarations(css: string, report: (message: string, part: TextPart) => void): TextPart[] {
  // Spaces keep everything after a comment in its place.
  const text = css.replace(/\/\*(?:.*?\*\/|.*$)/gs, (comment, start: number) => {
    if (!/^\/\*.*\*\/$/s.test(comment)) {
      report('A comment has no end.', { text: '/*', start });
    }

    return ' '.repeat(comment.length);
  });

  let position = 0;

  return text
    .split(';')
    .map((part) => {
      const start = position;
      position += part.length + 1;
      return trimPart(part, start);
    })
    .filter((part) => part.text !== '');
}

/** Leaves out the white space around a part that starts at a position. */
function trimPart(text: string, start: number): TextPart {
  return { text: text.trim(), start: start + text.length - text.trimStart().length };
}
