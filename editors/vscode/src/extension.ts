import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import * as vscode from 'vscode';
import { findClassContext } from './classContext.ts';
import { readOrder, type OrderData } from './classOrder.ts';
import { sortClassLists } from './classSorter.ts';
import { suggest, suggestForTheme, type ClassList, type Suggestion } from './classList.ts';
import { findColors } from './colorFinder.ts';
import { findOverriddenClasses } from './overriddenClasses.ts';
import { ThemeFiles } from './themeFiles.ts';
import { findThemeContext, findThemes } from './themeText.ts';
import { parseTheme } from './themeVariables.ts';

/** By file name, because the language id depends on which Avalonia extension is installed. */
const axamlFiles: vscode.DocumentSelector = { pattern: '**/*.axaml' };

/** Characters that start a class, a variant, a value or the next part of a name. */
const triggerCharacters = ['"', "'", ' ', ':', '-', '('];

/** Only runs on save for those who ask for it in editor.codeActionsOnSave. */
const sortKind = vscode.CodeActionKind.Source.append('sortTwClasses');

/** The square before a color. A color provider would draw one too, but also opens a picker, which cannot write a class. */
const swatch: vscode.DecorationRenderOptions = {
  before: { contentText: ' ', width: '0.8em', height: '0.8em', margin: '0.1em 0.2em 0', border: '0.1em solid' },
  light: { before: { borderColor: '#000000' } },
  dark: { before: { borderColor: '#eeeeee' } },
  rangeBehavior: vscode.DecorationRangeBehavior.ClosedClosed,
};

export function activate(context: vscode.ExtensionContext): void {
  const read = (file: string) => readFileSync(join(__dirname, file), 'utf8');
  const list: ClassList = JSON.parse(read('classes.json'));
  const order = readOrder(read('class-order.txt'), JSON.parse(read('variant-order.json')), list.colors, JSON.parse(read('class-properties.json')));
  const themes = new ThemeFiles(list);
  const problems = vscode.languages.createDiagnosticCollection('twclass');
  const check = (document: vscode.TextDocument) => markProblems(list, order, themes, problems, document);
  const swatches = vscode.window.createTextEditorDecorationType(swatch);
  const showColors = (editors: readonly vscode.TextEditor[]) => editors.forEach((editor) => void markColors(order, themes, swatches, editor));

  context.subscriptions.push(
    themes,
    problems,
    swatches,
    vscode.window.onDidChangeVisibleTextEditors(showColors),
    vscode.workspace.onDidChangeTextDocument(({ document }) =>
      showColors(vscode.window.visibleTextEditors.filter((editor) => editor.document === document))),
    vscode.workspace.onDidChangeConfiguration((change) => {
      if (change.affectsConfiguration('editor.colorDecorators')) {
        showColors(vscode.window.visibleTextEditors);
      }
    }),
    themes.onDidChange(() => showColors(vscode.window.visibleTextEditors)),
    vscode.workspace.onDidOpenTextDocument(check),
    vscode.workspace.onDidChangeTextDocument(({ document }) => check(document)),
    vscode.workspace.onDidCloseTextDocument(({ uri }) => problems.delete(uri)),
    themes.onDidChange(() => vscode.workspace.textDocuments.forEach(check)),
    vscode.languages.registerCompletionItemProvider(
      axamlFiles,
      { provideCompletionItems: (document, position) => provideItems(themes, document, position) },
      ...triggerCharacters,
    ),
    vscode.commands.registerTextEditorCommand('twclass.sortClasses', (editor, builder) => {
      const { document, selections, options } = editor;
      const edits = selections.every((selection) => selection.isEmpty)
        ? sortDocument(order, themes, document, options)
        : selections.flatMap((selection) => sortDocument(order, themes, document, options, selection));

      // Two selections can touch the same classes.
      const unique = new Map(edits.map((edit) => [document.offsetAt(edit.range.start), edit]));
      unique.forEach(({ range, newText }) => builder.replace(range, newText));
    }),
    vscode.languages.registerCodeActionsProvider(
      axamlFiles,
      { provideCodeActions: (document, _, { only }) => provideSortAction(order, themes, document, only) },
      { providedCodeActionKinds: [sortKind] },
    ),
  );

  vscode.workspace.textDocuments.forEach(check);
  showColors(vscode.window.visibleTextEditors);
  void themes.load();
}

/** Underlines the mistakes in tw:Tw.Theme, which the build reports too, and the classes without effect. */
function markProblems(
  list: ClassList,
  order: OrderData,
  themes: ThemeFiles,
  problems: vscode.DiagnosticCollection,
  document: vscode.TextDocument,
): void {
  if (!document.uri.path.endsWith('.axaml')) {
    return;
  }

  const axaml = document.getText();
  const theme = themes.find(document.uri);
  const mistakes = findThemes(axaml).flatMap((part) =>
    parseTheme(list, part.text).problems.map(({ message, start, length }) => {
      // Nothing is there, as after the colon of "--spacing:;", so the character before gets the line.
      const first = part.start + (length === 0 ? Math.max(start - 1, 0) : start);
      return { message, start: first, length: Math.max(length, 1) };
    }),
  );
  const found = [...mistakes, ...findOverriddenClasses(order, theme, axaml)].map(({ message, start, length }) => {
    const range = new vscode.Range(document.positionAt(start), document.positionAt(start + length));
    const diagnostic = new vscode.Diagnostic(range, message, vscode.DiagnosticSeverity.Warning);
    diagnostic.source = 'TwClass';
    return diagnostic;
  });
  problems.set(document.uri, found);
}

/** The last squares of each editor. Earlier ones can take longer to come, and are out of date then. */
const lastMarks = new WeakMap<vscode.TextEditor, vscode.DecorationOptions[]>();

/** Draws a square before each color class and each color of a theme, unless the user turned color squares off. */
async function markColors(order: OrderData, themes: ThemeFiles, swatches: vscode.TextEditorDecorationType, editor: vscode.TextEditor): Promise<void> {
  const { document } = editor;

  if (!document.uri.path.endsWith('.axaml')) {
    return;
  }

  const isOn = vscode.workspace.getConfiguration('editor', document).get<boolean>('colorDecorators', true);
  const colors = isOn ? findColors(order, themes.find(document.uri), document.getText()) : [];
  const decorations = colors.map(({ start, length, color }) => ({
    range: new vscode.Range(document.positionAt(start), document.positionAt(start + length)),
    renderOptions: { before: { backgroundColor: color } },
  }));

  lastMarks.set(editor, decorations);

  // VS Code itself draws a square for some colors in any file, such as #0af after a space.
  const drawn = colors.length === 0 ? [] : await findDrawnColors(document);

  if (lastMarks.get(editor) === decorations) {
    editor.setDecorations(swatches, decorations.filter(({ range }) => !drawn.some((other) => range.contains(other))));
  }
}

async function findDrawnColors(document: vscode.TextDocument): Promise<vscode.Range[]> {
  try {
    const colors = await vscode.commands.executeCommand<vscode.ColorInformation[]>('vscode.executeDocumentColorProvider', document.uri);
    return colors.map(({ range }) => range);
  } catch {
    // The document was closed in the meantime.
    return [];
  }
}

function provideSortAction(
  order: OrderData,
  themes: ThemeFiles,
  document: vscode.TextDocument,
  only: vscode.CodeActionKind | undefined,
): vscode.CodeAction[] {
  // VS Code also asks each time the caret moves, but shows source actions only when it asks for them.
  if (only === undefined || !only.contains(sortKind)) {
    return [];
  }

  const editor = vscode.window.visibleTextEditors.find((visible) => visible.document === document);
  const edits = sortDocument(order, themes, document, editor?.options ?? {});

  if (edits.length === 0) {
    return [];
  }

  const action = new vscode.CodeAction('Sort Tailwind Classes', sortKind);
  action.edit = new vscode.WorkspaceEdit();
  action.edit.set(document.uri, edits);
  return [action];
}

function sortDocument(
  order: OrderData,
  themes: ThemeFiles,
  document: vscode.TextDocument,
  { insertSpaces, tabSize }: vscode.TextEditorOptions,
  selection?: vscode.Selection,
): vscode.TextEdit[] {
  const settings = vscode.workspace.getConfiguration('editor', document);
  const usesSpaces = insertSpaces ?? settings.get<boolean>('insertSpaces', true);
  const size = tabSize ?? settings.get<number>('tabSize', 4);
  const options = {
    maxLength: vscode.workspace.getConfiguration('twclass', document).get<number>('sort.maxLength', 100),
    indent: usesSpaces ? ' '.repeat(Number(size)) : '\t',
    lineBreak: document.eol === vscode.EndOfLine.CRLF ? '\r\n' : '\n',
  };
  const range = selection && { start: document.offsetAt(selection.start), end: document.offsetAt(selection.end) };

  return sortClassLists(order, themes.find(document.uri).variables, document.getText(), options, range).map(({ start, length, text }) =>
    vscode.TextEdit.replace(new vscode.Range(document.positionAt(start), document.positionAt(start + length)), text));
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
