/**
 * The class at the caret: its variants, the part of the name before the caret, and how many characters of the name
 * follow the caret.
 */
export interface ClassContext {
  variants: string[];
  partial: string;
  after: number;
  /** When the caret is in the name of a theme variable: the partial is a part of that name, and the class goes on around it. */
  variable?: VariablePlace;
}

/** The class around the name of a variable, without its variants. */
export interface VariablePlace {
  /** What stands before the name: bg-( or shadow-[0_0_4px_var( */
  before: string;
  /** The brackets that are still missing after the name. */
  closing: string;
  /** What stands after the name when the class is complete, with the brackets that are missing now. */
  rest: string;
}

const attributeName = 'Tw.Class';

/** The start of a class with a variable, and of the name: bg-(--br, text-(length:--te, bg-[var(--br and p-[4px_var(--sp. */
const variableStart = /^([^[(]*-(?:\((?:[a-z-]+:)?|\[(?:.*[^A-Za-z\d-])?var\())([\w\u0080-\uffff-]*)$/;

/** The same for a modifier, without its slash. */
const modifierStart = /^(\(|\[var\()([\w\u0080-\uffff-]*)$/;

/**
 * Finds the class at the caret, or undefined when the caret is not where a class name goes. The Visual Studio extension
 * has the same logic in ClassContext.cs; class-list/context-cases.json tests both.
 */
export function findClassContext(before: string, after: string): ClassContext | undefined {
  const nameStart = before.lastIndexOf(attributeName);

  // The name follows a namespace prefix (tw:Tw.Class).
  if (nameStart < 1 || before[nameStart - 1] !== ':') {
    return undefined;
  }

  const value = /^\s*=\s*(?:"([^"<]*)|'([^'<]*))$/.exec(before.slice(nameStart + attributeName.length));
  const classList = value?.[1] ?? value?.[2];

  // A markup extension such as {Binding} is not a class list.
  if (classList === undefined || classList.startsWith('{')) {
    return undefined;
  }

  const token = /\S*$/.exec(classList)![0];

  const parts = splitVariants(token);
  const partial = parts.pop()!;

  // The important modifier (p-4!) is not part of the name.
  const rest = /^[^\s"'<>!]*/.exec(after)![0];
  const variable = findVariable(partial, rest);

  if (variable !== undefined) {
    return { variants: parts, ...variable };
  }

  // Arbitrary values (w-[120px]) are free text, but a class can follow a complete one in a variant (min-[600px]:).
  if (partial.includes('[')) {
    return undefined;
  }

  return { variants: parts, partial, after: rest.length };
}

/** Finds the name of a variable at the caret, between the two parts of a class. */
function findVariable(start: string, end: string): Required<Omit<ClassContext, 'variants'>> | undefined {
  const modifier = indexOutsideBrackets(start, '/') + 1;
  const [, open, partial] = (modifier > 0 ? modifierStart : variableStart).exec(start.slice(modifier)) ?? [];

  if (partial === undefined) {
    return undefined;
  }

  const after = /^[\w\u0080-\uffff-]*/.exec(end)![0].length;
  const following = end.slice(after);
  const hasParenthesis = following.startsWith(')');
  const bracket = open.includes('[') && !following.includes(']') ? ']' : '';

  // A longer value may go on after the variable, so its bracket stays open.
  const closing = hasParenthesis ? '' : `)${/\[(?:[a-z-]+:)?var\($/.test(open) ? bracket : ''}`;
  const rest = hasParenthesis ? following + bracket : `)${bracket}${following}`;
  return { partial, after, variable: { before: start.slice(0, modifier) + open, closing, rest } };
}

/** Splits at the colons, except those inside brackets ([&:hover]:p-4) and parentheses (text-(length:--name)). */
export function splitVariants(token: string): string[] {
  const parts: string[] = [];
  let rest = token;

  for (let colon = indexOutsideBrackets(rest, ':'); colon >= 0; colon = indexOutsideBrackets(rest, ':')) {
    parts.push(rest.slice(0, colon));
    rest = rest.slice(colon + 1);
  }

  return [...parts, rest];
}

/**
 * Finds the first place of a character that is not in brackets or parentheses, or -1: the colon after a variant and the slash
 * in front of a modifier (bg-red-500/50). The library does the same in Brackets.cs.
 */
export function indexOutsideBrackets(text: string, character: string): number {
  let depth = 0;
  let isInParentheses = false;

  for (let index = 0; index < text.length; index++) {
    const current = text[index];

    if (current === character && depth === 0 && !isInParentheses) {
      return index;
    }

    // Only the brackets around a value count, not what is in it.
    isInParentheses = depth === 0 && (current === '(' || (isInParentheses && current !== ')'));
    depth += isInParentheses ? 0 : current === '[' ? 1 : current === ']' ? -1 : 0;
  }

  return -1;
}
