import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import * as vscode from 'vscode';
import { findClassContext } from './classContext.ts';
import { suggest, suggestForTheme, type ClassList, type Suggestion } from './classList.ts';
import { ThemeFiles } from './themeFiles.ts';
import { findThemeContext, findThemes } from './themeText.ts';
import { parseTheme } from './themeVariables.ts';

/** By file name, because the language id depends on which Avalonia extension is installed. */
const axamlFiles: vscode.DocumentSelector = { pattern: '**/*.axaml' };

/** Characters that start a class, a variant, a value or the next part of a name. */
const triggerCharacters = ['"', "'", ' ', ':', '-', '('];

export function activate(context: vscode.ExtensionContext): void {
  const list: ClassList = JSON.parse(readFileSync(join(__dirname, 'classes.json'), 'utf8'));
  const themes = new ThemeFiles(list);
  const problems = vscode.languages.createDiagnosticCollection('twclass');
  const check = (document: vscode.TextDocument) => markProblems(list, problems, document);

  context.subscriptions.push(
    themes,
    problems,
    vscode.workspace.onDidOpenTextDocument(check),
    vscode.workspace.onDidChangeTextDocument(({ document }) => check(document)),
    vscode.workspace.onDidCloseTextDocument(({ uri }) => problems.delete(uri)),
    vscode.languages.registerCompletionItemProvider(
      axamlFiles,
      { provideCompletionItems: (document, position) => provideItems(themes, document, position) },
      ...triggerCharacters,
    ),
  );

  vscode.workspace.textDocuments.forEach(check);
  void themes.load();
}

/** Underlines the mistakes in tw:Tw.Theme, which the build reports too. */
function markProblems(list: ClassList, problems: vscode.DiagnosticCollection, document: vscode.TextDocument): void {
  if (!document.uri.path.endsWith('.axaml')) {
    return;
  }

  const found = findThemes(document.getText()).flatMap((theme) =>
    parseTheme(list, theme.text).problems.map(({ message, start, length }) => {
      // Nothing is there, as after the colon of "--spacing:;", so the character before gets the line.
      const first = theme.start + (length === 0 ? Math.max(start - 1, 0) : start);
      const range = new vscode.Range(document.positionAt(first), document.positionAt(first + Math.max(length, 1)));
      const diagnostic = new vscode.Diagnostic(range, message, vscode.DiagnosticSeverity.Warning);
      diagnostic.source = 'TwClass';
      return diagnostic;
    }),
  );
  problems.set(document.uri, found);
}

function provideItems(
  themes: ThemeFiles,
  document: vscode.TextDocument,
  position: vscode.Position,
): vscode.CompletionItem[] | undefined {
  const before = document.getText(new vscode.Range(new vscode.Position(0, 0), position));
  const after = document.lineAt(position).text.slice(position.character);
  const inClass = findClassContext(before, after);
  const inTheme = inClass === undefined ? findThemeContext(before, after) : undefined;
  const context = inClass ?? inTheme;

  if (context === undefined) {
    return undefined;
  }

  const { list, variables } = themes.find(document.uri);
  const suggestions = inClass === undefined ? suggestForTheme(list, inTheme!, variables) : suggest(list, inClass);
  const start = position.translate(0, -context.partial.length);
  const range = { inserting: new vscode.Range(start, position), replacing: new vscode.Range(start, position.translate(0, context.after)) };

  return suggestions.map((suggestion, index) => toItem(suggestion, index, range));
}

function toItem(
  { text, detail, color, isVariant, isOpen }: Suggestion,
  index: number,
  range: { inserting: vscode.Range; replacing: vscode.Range },
): vscode.CompletionItem {
  const item = new vscode.CompletionItem(text, vscode.CompletionItemKind.Constant);
  item.detail = detail;
  item.range = range;

  // Keeps Tailwind's order, where p-2 comes before p-10.
  item.sortText = String(index).padStart(5, '0');

  if (isOpen) {
    item.command = { command: 'editor.action.triggerSuggest', title: 'Suggest what follows' };
  }

  if (isVariant) {
    item.kind = vscode.CompletionItemKind.Module;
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
