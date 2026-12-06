import { MarkdownNode } from './markdown-node';
import { parseMarkdown } from './parse-markdown';

const DOCUMENT_ID = '0190a2b4-7c3d-7e5f-8a9b-0c1d2e3f4a5b';

function text(value: string): MarkdownNode {
  return { kind: 'text', text: value };
}

describe('parseMarkdown', () => {
  it('parses headings, paragraphs and emphasis', () => {
    expect(parseMarkdown('## Terms\n\nThe **notice** is *short*.')).toEqual([
      { kind: 'heading', level: 2, children: [text('Terms')] },
      {
        kind: 'paragraph',
        children: [
          text('The '),
          { kind: 'strong', children: [text('notice')] },
          text(' is '),
          { kind: 'emphasis', children: [text('short')] },
          text('.'),
        ],
      },
    ]);
  });

  it('parses numbered lists with their first number', () => {
    expect(parseMarkdown('3. First\n4. Second')).toEqual([
      {
        kind: 'orderedList',
        start: 3,
        children: [
          {
            kind: 'listItem',
            children: [{ kind: 'paragraph', children: [text('First')] }],
          },
          {
            kind: 'listItem',
            children: [{ kind: 'paragraph', children: [text('Second')] }],
          },
        ],
      },
    ]);
  });

  it('parses inline code and code blocks as text', () => {
    expect(parseMarkdown('Run `npm ci`\n\n```\n<b>raw</b>\n```')).toEqual([
      {
        kind: 'paragraph',
        children: [text('Run '), { kind: 'inlineCode', text: 'npm ci' }],
      },
      { kind: 'codeBlock', text: '<b>raw</b>\n' },
    ]);
  });

  it('parses tables with the alignment of their cells', () => {
    const [table] = parseMarkdown('| Term | Days |\n|:-|-:|\n| Notice | 90 |');

    expect(table).toEqual({
      kind: 'table',
      children: [
        {
          kind: 'tableHead',
          children: [
            {
              kind: 'tableRow',
              children: [
                {
                  kind: 'tableHeaderCell',
                  align: 'left',
                  children: [text('Term')],
                },
                {
                  kind: 'tableHeaderCell',
                  align: 'right',
                  children: [text('Days')],
                },
              ],
            },
          ],
        },
        {
          kind: 'tableBody',
          children: [
            {
              kind: 'tableRow',
              children: [
                {
                  kind: 'tableCell',
                  align: 'left',
                  children: [text('Notice')],
                },
                { kind: 'tableCell', align: 'right', children: [text('90')] },
              ],
            },
          ],
        },
      ],
    });
  });

  it('parses citation markers into citations of their document', () => {
    expect(
      parseMarkdown(`Ninety days.[[${DOCUMENT_ID.toUpperCase()}]]`),
    ).toEqual([
      {
        kind: 'paragraph',
        children: [
          text('Ninety days.'),
          { kind: 'citation', documentId: DOCUMENT_ID },
        ],
      },
    ]);
  });

  it('keeps markers that are not document ids as text', () => {
    expect(parseMarkdown('See [[not an id]]')).toEqual([
      { kind: 'paragraph', children: [text('See [[not an id]]')] },
    ]);
  });

  it('turns links into their label followed by their address', () => {
    expect(parseMarkdown('[the terms](https://example.com/terms)')).toEqual([
      {
        kind: 'paragraph',
        children: [text('the terms'), text(' (https://example.com/terms)')],
      },
    ]);
  });

  it('turns images into their alternative text', () => {
    expect(parseMarkdown('![Logo](https://example.com/logo.png)')).toEqual([
      { kind: 'paragraph', children: [text('Logo')] },
    ]);
  });

  it('keeps raw html as text', () => {
    expect(parseMarkdown('<b>bold</b>')).toEqual([
      { kind: 'paragraph', children: [text('<b>bold</b>')] },
    ]);
  });

  it('keeps the content of unsupported elements', () => {
    expect(parseMarkdown('> Quoted')).toEqual([
      { kind: 'paragraph', children: [text('Quoted')] },
    ]);
  });
});
