import MarkdownIt, { type StateInline, type Token } from 'markdown-it';
import {
  MarkdownAlign,
  MarkdownElementNode,
  MarkdownNode,
} from './markdown-node';

type ChildrenOf = (children: readonly MarkdownNode[]) => MarkdownNode[];

interface Frame {
  readonly create: ChildrenOf | null;
  readonly children: MarkdownNode[];
}

const CITATION_MARKER =
  /^\[\[([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})\]\]/i;
const OPENING_BRACKET = 0x5b;
const CITATION_TOKEN = 'citation';
const ALIGNMENTS: readonly MarkdownAlign[] = ['left', 'center', 'right'];
const HEADING_TAG_PREFIX = 'h';
const SOFT_BREAK = '\n';

const ELEMENTS: Readonly<Record<string, MarkdownElementNode['kind']>> = {
  paragraph_open: 'paragraph',
  bullet_list_open: 'bulletList',
  list_item_open: 'listItem',
  table_open: 'table',
  thead_open: 'tableHead',
  tbody_open: 'tableBody',
  tr_open: 'tableRow',
  strong_open: 'strong',
  em_open: 'emphasis',
  s_open: 'strikethrough',
};

const PARSER = new MarkdownIt('default', {
  html: false,
  linkify: false,
  typographer: false,
});
PARSER.inline.ruler.before('link', CITATION_TOKEN, citationRule);

/**
 * Parses a markdown text into the tree of the nodes the renderer supports. Raw HTML stays text, images become their
 * alternative text, links become their label followed by their address, citation markers become citation nodes, and
 * the content of any other element is kept as its children.
 *
 * @param markdown The markdown text.
 * @returns The nodes at the top level of the text.
 */
export function parseMarkdown(markdown: string): readonly MarkdownNode[] {
  return toNodes(PARSER.parse(markdown, {}));
}

function citationRule(state: StateInline, silent: boolean): boolean {
  if (state.src.charCodeAt(state.pos) !== OPENING_BRACKET) {
    return false;
  }
  const marker = CITATION_MARKER.exec(state.src.slice(state.pos));
  if (marker === null) {
    return false;
  }
  if (!silent) {
    state.push(CITATION_TOKEN, '', 0).content = marker[1].toLowerCase();
  }
  state.pos += marker[0].length;
  return true;
}

function toNodes(tokens: readonly Token[]): MarkdownNode[] {
  const root: Frame = { create: null, children: [] };
  const stack: Frame[] = [root];
  for (const token of tokens) {
    const current = stack[stack.length - 1] ?? root;
    if (token.nesting === 1) {
      stack.push({ create: containerOf(token), children: [] });
    } else if (token.nesting === -1 && stack.length > 1) {
      const closed = stack.pop() ?? root;
      const parent = stack[stack.length - 1] ?? root;
      parent.children.push(...close(closed));
    } else {
      current.children.push(...leafNodes(token));
    }
  }
  return root.children;
}

function close(frame: Frame): MarkdownNode[] {
  return frame.create === null ? frame.children : frame.create(frame.children);
}

function containerOf(token: Token): ChildrenOf | null {
  const element = ELEMENTS[token.type];
  if (element !== undefined) {
    return (children) => [{ kind: element, children }];
  }
  switch (token.type) {
    case 'heading_open':
      return headingOf(token);
    case 'ordered_list_open':
      return orderedListOf(token);
    case 'th_open':
    case 'td_open':
      return tableCellOf(token);
    case 'link_open':
      return linkOf(token);
    default:
      return null;
  }
}

function headingOf(token: Token): ChildrenOf {
  const level = Number(token.tag.slice(HEADING_TAG_PREFIX.length));
  return (children) => [{ kind: 'heading', level, children }];
}

function orderedListOf(token: Token): ChildrenOf {
  const start = Number(token.attrGet('start') ?? 1);
  return (children) => [{ kind: 'orderedList', start, children }];
}

function tableCellOf(token: Token): ChildrenOf {
  const kind = token.type === 'th_open' ? 'tableHeaderCell' : 'tableCell';
  const style = String(token.attrGet('style') ?? '');
  const align =
    ALIGNMENTS.find((alignment) => style.endsWith(alignment)) ?? null;
  return (children) => [{ kind, align, children }];
}

function linkOf(token: Token): ChildrenOf | null {
  if (token.markup === 'autolink') {
    return null;
  }
  const href = String(token.attrGet('href') ?? '');
  return (children) => [...children, { kind: 'text', text: ` (${href})` }];
}

function leafNodes(token: Token): MarkdownNode[] {
  switch (token.type) {
    case 'inline':
      return toNodes(token.children ?? []);
    case 'softbreak':
      return [{ kind: 'text', text: SOFT_BREAK }];
    case 'hardbreak':
      return [{ kind: 'lineBreak' }];
    case 'code_inline':
      return [{ kind: 'inlineCode', text: token.content }];
    case 'fence':
    case 'code_block':
      return [{ kind: 'codeBlock', text: token.content }];
    case CITATION_TOKEN:
      return [{ kind: 'citation', documentId: token.content }];
    default:
      return token.content === ''
        ? []
        : [{ kind: 'text', text: token.content }];
  }
}
