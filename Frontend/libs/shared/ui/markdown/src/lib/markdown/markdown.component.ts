import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { CitationChipComponent } from '../citation-chip/citation-chip.component';
import { parseMarkdown } from '../parse-markdown';
import { MarkdownNodesDirective } from './markdown-nodes.directive';

/**
 * A document cited by a markdown text.
 */
export interface MarkdownCitation {
  documentId: string;
  documentName: string;
}

interface CitedSource {
  readonly number: number;
  readonly documentName: string;
}

/**
 * Renders an untrusted markdown text with Angular templates only, never as HTML: paragraphs, headings, lists,
 * emphasis, code and tables; raw HTML and images stay text, links are never clickable and show their address, and the
 * citation markers of the listed documents become numbered citation chips.
 */
@Component({
  imports: [CitationChipComponent, MarkdownNodesDirective, NgTemplateOutlet],
  selector: 'kb-markdown',
  styleUrl: './markdown.component.scss',
  templateUrl: './markdown.component.html',
})
export class MarkdownComponent {
  /**
   * The markdown text.
   */
  public readonly content = input.required<string>();

  /**
   * The documents the text cites, in the order it first cites them; a marker of any other document is not shown.
   */
  public readonly citations = input<readonly MarkdownCitation[]>([]);

  protected readonly nodes = computed(() => parseMarkdown(this._content()));

  private readonly _content = this.content;
  private readonly _citations = this.citations;
  private readonly _sources = computed(
    () =>
      new Map(
        this._citations().map((citation, index): [string, CitedSource] => [
          citation.documentId.toLowerCase(),
          { number: index + 1, documentName: citation.documentName },
        ]),
      ),
  );

  protected source(documentId: string): CitedSource | null {
    return this._sources().get(documentId) ?? null;
  }
}
