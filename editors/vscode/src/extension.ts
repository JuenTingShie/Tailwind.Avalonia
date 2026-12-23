import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import * as vscode from 'vscode';
import { findClassContext } from './classContext.ts';
import { suggest, type ClassList, type Suggestion } from './classList.ts';

/** By file name, because the language id depends on which Avalonia extension is installed. */
const axamlFiles: vscode.DocumentSelector = { pattern: '**/*.axaml' };

/** Characters that start a class, a variant or the next part of a name. */
const triggerCharacters = ['"', "'", ' ', ':', '-'];

export function activate(context: vscode.ExtensionContext): void {
  const list: ClassList = JSON.parse(readFileSync(join(__dirname, 'classes.json'), 'utf8'));

  context.subscriptions.push(
    vscode.languages.registerCompletionItemProvider(
      axamlFiles,
      { provideCompletionItems: (document, position) => provideItems(list, document, position) },
      ...triggerCharacters,
    ),
  );
}

function provideItems(
  list: ClassList,
  document: vscode.TextDocument,
  position: vscode.Position,
): vscode.CompletionItem[] | undefined {
  const before = document.getText(new vscode.Range(new vscode.Position(0, 0), position));
  const after = document.lineAt(position).text.slice(position.character);
  const context = findClassContext(before, after);

  if (context === undefined) {
    return undefined;
  }

  const start = position.translate(0, -context.partial.length);
  const range = { inserting: new vscode.Range(start, position), replacing: new vscode.Range(start, position.translate(0, context.after)) };

  return suggest(list, context).map((suggestion, index) => toItem(suggestion, index, range));
}

function toItem(
  { text, detail, color, isVariant }: Suggestion,
  index: number,
  range: { inserting: vscode.Range; replacing: vscode.Range },
): vscode.CompletionItem {
  const item = new vscode.CompletionItem(text, vscode.CompletionItemKind.Constant);
  item.detail = detail;
  item.range = range;

  // Keeps Tailwind's order, where p-2 comes before p-10.
  item.sortText = String(index).padStart(5, '0');

  if (isVariant) {
    item.kind = vscode.CompletionItemKind.Module;
    item.command = { command: 'editor.action.triggerSuggest', title: 'Suggest classes' };
  } else if (color !== undefined) {
    // VS Code draws the swatch when the documentation is a color.
    item.kind = vscode.CompletionItemKind.Color;
    item.documentation = toCssColor(color);
  }

  return item;
}

/** VS Code does not read #rrggbbaa here, so a color with an alpha becomes rgba(). */
function toCssColor(color: string): string {
  if (color.length <= '#rrggbb'.length) {
    return color;
  }

  const [red, green, blue, alpha] = [1, 3, 5, 7].map((start) => parseInt(color.slice(start, start + 2), 16));
  return `rgba(${red}, ${green}, ${blue}, ${(alpha / 255).toFixed(2)})`;
}
