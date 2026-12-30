import * as vscode from 'vscode';
import type { OrderData } from './classOrder.ts';
import { findColors } from './colorFinder.ts';
import { findPlainColors, replaceColor } from './colorPicker.ts';
import type { ThemeFiles } from './themeFiles.ts';

/** Tells VS Code which text in an AXAML file is a color. VS Code draws the squares and has the picker. */
export class ColorProvider implements vscode.Disposable, vscode.DocumentColorProvider {
  private readonly order: OrderData;
  private readonly themes: ThemeFiles;
  private readonly subscription: vscode.Disposable;
  private registration: vscode.Disposable;

  constructor(order: OrderData, themes: ThemeFiles) {
    this.order = order;
    this.themes = themes;
    this.registration = this.register();
    this.subscription = themes.onDidChange((edited) => {
      // VS Code asks again for a file that was edited, but only a new registration makes it ask for the others.
      if (vscode.window.visibleTextEditors.some(({ document: { uri } }) => uri.path.endsWith('.axaml') && uri.toString() !== edited?.toString())) {
        this.registration.dispose();
        this.registration = this.register();
      }
    });
  }

  provideDocumentColors(document: vscode.TextDocument): vscode.ColorInformation[] {
    const axaml = document.getText();
    return [...findColors(this.order, this.themes.find(document.uri), axaml), ...findPlainColors(this.order, axaml)].map(({ start, length, color }) =>
      new vscode.ColorInformation(new vscode.Range(document.positionAt(start), document.positionAt(start + length)), toColor(color)));
  }

  provideColorPresentations(color: vscode.Color, { document, range }: { document: vscode.TextDocument; range: vscode.Range }): vscode.ColorPresentation[] {
    const start = document.offsetAt(range.start);
    const part = { start, length: document.offsetAt(range.end) - start };
    return [new vscode.ColorPresentation(replaceColor(this.order, this.themes.find(document.uri).variables, document.getText(), part, toHex(color)))];
  }

  dispose(): void {
    this.subscription.dispose();
    this.registration.dispose();
  }

  private register(): vscode.Disposable {
    return vscode.languages.registerColorProvider({ pattern: '**/*.axaml' }, this);
  }
}

/** Reads #rrggbb or #rrggbbaa. */
function toColor(color: string): vscode.Color {
  const [red, green, blue, alpha] = [1, 3, 5, 7].map((start) => parseInt(color.slice(start, start + 2) || 'ff', 16) / 255);
  return new vscode.Color(red, green, blue, alpha);
}

function toHex({ red, green, blue, alpha }: vscode.Color): string {
  const digits = [red, green, blue, alpha].map((part) => Math.round(part * 255).toString(16).padStart(2, '0'));
  return `#${digits.slice(0, alpha === 1 ? 3 : 4).join('')}`;
}
