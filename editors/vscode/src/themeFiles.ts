import * as vscode from 'vscode';
import { applyTheme, type ClassList } from './classList.ts';
import { findClosest, findThemes } from './themeText.ts';
import { parseTheme, type ThemeVariables, type VariableSource } from './themeVariables.ts';

/** A theme, and the class list for it. */
export interface Theme {
  variables: ThemeVariables;
  source: VariableSource;
  list: ClassList;
}

/** Folders with copies of files. */
const ignored = '**/{bin,obj,node_modules}/**';

/** Knows the text of tw:Tw.Theme in every AXAML file of the workspace. */
export class ThemeFiles implements vscode.Disposable {
  /** The text of the theme by the path of its file. */
  private readonly texts = new Map<string, string>();

  /** The themes by their text. Making a class list takes some milliseconds, which is too long for each key. */
  private readonly themes = new Map<string | undefined, Theme>();

  private readonly subscriptions: vscode.Disposable[] = [];
  private readonly changed = new vscode.EventEmitter<vscode.Uri | undefined>();

  /** Fires when the text of a theme changes, with its file when that was edited in the editor. */
  readonly onDidChange = this.changed.event;
  private readonly list: ClassList;

  constructor(list: ClassList) {
    this.list = list;
    const watcher = vscode.workspace.createFileSystemWatcher('**/*.axaml');
    this.subscriptions.push(
      this.changed,
      watcher,
      watcher.onDidCreate((file) => this.readFile(file)),
      watcher.onDidChange((file) => this.readFile(file)),
      watcher.onDidDelete((file) => this.setText(file, undefined)),
      vscode.workspace.onDidChangeTextDocument(({ document }) => this.readDocument(document)),
      // What was not saved is gone.
      vscode.workspace.onDidCloseTextDocument((document) => this.readFile(document.uri)),
    );
  }

  async load(): Promise<void> {
    const files = await vscode.workspace.findFiles('**/*.axaml', ignored);
    await Promise.all(files.map((file) => this.readFile(file)));
  }

  /** The theme of the app that a file belongs to, or Tailwind's default theme. */
  find(file: vscode.Uri): Theme {
    const closest = findClosest(pathOf(file), [...this.texts.keys()]);
    const text = closest === undefined ? undefined : this.texts.get(closest)!;
    let theme = this.themes.get(text);

    if (theme === undefined) {
      const { variables, source } = parseTheme(this.list, text);
      theme = { variables, source, list: applyTheme(this.list, variables) };

      // Every key in the text of a theme makes another one.
      if (this.themes.size >= 8) {
        this.themes.clear();
      }

      this.themes.set(text, theme);
    }

    return theme;
  }

  dispose(): void {
    this.subscriptions.forEach((subscription) => subscription.dispose());
  }

  private async readFile(file: vscode.Uri): Promise<void> {
    if (file.scheme !== 'file' || !file.path.endsWith('.axaml') || /\/(?:bin|obj|node_modules)\//.test(file.path)) {
      return;
    }

    // The editor can have a newer text than the disk.
    const open = vscode.workspace.textDocuments.find((document) => !document.isClosed && document.uri.toString() === file.toString());

    try {
      this.update(file, open?.getText() ?? new TextDecoder().decode(await vscode.workspace.fs.readFile(file)));
    } catch {
      // It was deleted in the meantime.
      this.setText(file, undefined);
    }
  }

  private readDocument(document: vscode.TextDocument): void {
    if (document.uri.scheme === 'file' && document.uri.path.endsWith('.axaml')) {
      this.update(document.uri, document.getText(), document.uri);
    }
  }

  private update(file: vscode.Uri, axaml: string, edited?: vscode.Uri): void {
    this.setText(file, findThemes(axaml).at(-1)?.text, edited);
  }

  private setText(file: vscode.Uri, text: string | undefined, edited?: vscode.Uri): void {
    const path = pathOf(file);

    if (this.texts.get(path) === text) {
      return;
    }

    if (text === undefined) {
      this.texts.delete(path);
    } else {
      this.texts.set(path, text);
    }

    this.changed.fire(edited);
  }
}

/** The path with a small drive letter. VS Code has both, depending on how the file was opened. */
function pathOf(file: vscode.Uri): string {
  return file.path.replace(/^\/[A-Z]:/, (drive) => drive.toLowerCase());
}
