/**
 * The alignment of the content of a table cell.
 */
export type MarkdownAlign = 'left' | 'center' | 'right';

/**
 * A run of plain text.
 */
export interface MarkdownTextNode {
  readonly kind: 'text';
  readonly text: string;
}

/**
 * A forced line break inside a block.
 */
export interface MarkdownLineBreakNode {
  readonly kind: 'lineBreak';
}

/**
 * Code inside a line of text, or a block of code.
 */
export interface MarkdownCodeNode {
  readonly kind: 'inlineCode' | 'codeBlock';
  readonly text: string;
}

/**
 * A reference to a document the answer is taken from.
 */
export interface MarkdownCitationNode {
  readonly kind: 'citation';
  readonly documentId: string;
}

/**
 * A heading, from level 1 (the most important) to 6.
 */
export interface MarkdownHeadingNode {
  readonly kind: 'heading';
  readonly level: number;
  readonly children: readonly MarkdownNode[];
}

/**
 * A numbered list, with the number of its first item.
 */
export interface MarkdownOrderedListNode {
  readonly kind: 'orderedList';
  readonly start: number;
  readonly children: readonly MarkdownNode[];
}

/**
 * A cell of a table, in its header or its body, with the alignment of its content.
 */
export interface MarkdownTableCellNode {
  readonly kind: 'tableHeaderCell' | 'tableCell';
  readonly align: MarkdownAlign | null;
  readonly children: readonly MarkdownNode[];
}

/**
 * A block or an inline element made only of its children.
 */
export interface MarkdownElementNode {
  readonly kind:
    | 'paragraph'
    | 'bulletList'
    | 'listItem'
    | 'table'
    | 'tableHead'
    | 'tableBody'
    | 'tableRow'
    | 'strong'
    | 'emphasis'
    | 'strikethrough';
  readonly children: readonly MarkdownNode[];
}

/**
 * A node of the tree a markdown text is parsed into: only the kinds the renderer supports.
 */
export type MarkdownNode =
  | MarkdownTextNode
  | MarkdownLineBreakNode
  | MarkdownCodeNode
  | MarkdownCitationNode
  | MarkdownHeadingNode
  | MarkdownOrderedListNode
  | MarkdownTableCellNode
  | MarkdownElementNode;
