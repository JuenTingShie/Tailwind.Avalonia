/**
 * The class at the caret: its variants, the part of the name before the caret, and how many characters of the name
 * follow the caret.
 */
export interface ClassContext {
  variants: string[];
  partial: string;
  after: number;
}

const attributeName = 'Tw.Class';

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

  // Arbitrary values (w-[120px]) are free text, but a class can follow a complete one in a variant (min-[600px]:).
  if (partial.includes('[')) {
    return undefined;
  }

  // The important modifier (p-4!) is not part of the name.
  return { variants: parts, partial, after: /^[^\s"'<>!]*/.exec(after)![0].length };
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
