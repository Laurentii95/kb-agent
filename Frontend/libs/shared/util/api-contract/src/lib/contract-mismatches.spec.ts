import * as z from 'zod';
import { contractMismatches } from './contract-mismatches';
import { JsonSchemaNode, OpenApiDocument } from './openapi-document';

const TAG = 'Collections';

function documentWith(
  response: JsonSchemaNode,
  components: Record<string, JsonSchemaNode> = {},
  request?: JsonSchemaNode,
): OpenApiDocument {
  return {
    paths: {
      '/api/internal/collections/{id}': {
        put: {
          operationId: 'UpdateCollection',
          tags: [TAG],
          ...(request !== undefined
            ? {
                requestBody: {
                  content: { 'application/json': { schema: request } },
                },
              }
            : {}),
          responses: {
            '200': { content: { 'application/json': { schema: response } } },
            '404': {},
          },
        },
      },
    },
    components: { schemas: components },
  };
}

const COLLECTION: JsonSchemaNode = {
  type: 'object',
  required: ['id', 'name', 'createdAt'],
  properties: {
    id: { type: 'string', format: 'uuid' },
    name: { type: 'string' },
    description: { type: ['null', 'string'] },
    documentCount: { type: ['integer', 'string'] },
    createdAt: { type: 'string', format: 'date-time' },
    status: { enum: ['Ready', 'Pending'] },
  },
};

const COLLECTION_RESPONSE = z.object({
  id: z.uuid(),
  name: z.string(),
  description: z.string().nullable().optional(),
  documentCount: z.int().optional(),
  createdAt: z.iso.datetime({ offset: true }),
  status: z.enum(['Pending', 'Ready']).optional(),
});

describe('contractMismatches', () => {
  it('finds no mismatch when the schemas match the document', () => {
    const document = documentWith(
      { $ref: '#/components/schemas/Collection' },
      { Collection: COLLECTION },
    );

    expect(
      contractMismatches(document, TAG, {
        UpdateCollection: { response: COLLECTION_RESPONSE },
      }),
    ).toEqual([]);
  });

  it('reports a missing, an extra and a different property', () => {
    const document = documentWith(COLLECTION);
    const response = COLLECTION_RESPONSE.omit({ name: true }).extend({
      createdAt: z.string(),
      extra: z.string(),
    });

    expect(
      contractMismatches(document, TAG, { UpdateCollection: { response } }),
    ).toEqual([
      'UpdateCollection response: required [createdAt,id,name] expected, [createdAt,extra,id] found',
      'UpdateCollection response.name: missing',
      'UpdateCollection response.createdAt: format date-time expected, undefined found',
      'UpdateCollection response.extra: not in the document',
    ]);
  });

  it('reports a nullability and an enum difference', () => {
    const document = documentWith(COLLECTION);
    const response = COLLECTION_RESPONSE.extend({
      description: z.string().optional(),
      status: z.enum(['Ready']).optional(),
    });

    expect(
      contractMismatches(document, TAG, { UpdateCollection: { response } }),
    ).toEqual([
      'UpdateCollection response.description: nullable true expected, false found',
      'UpdateCollection response.status: enum [Pending,Ready] expected, [Ready] found',
    ]);
  });

  it('compares the request body', () => {
    const document = documentWith(
      COLLECTION,
      {},
      {
        type: 'object',
        required: ['name'],
        properties: { name: { type: 'string' } },
      },
    );

    expect(
      contractMismatches(document, TAG, {
        UpdateCollection: {
          request: z.object({ name: z.string().optional() }),
          response: COLLECTION_RESPONSE,
        },
      }),
    ).toEqual(['UpdateCollection request: required [name] expected, [] found']);
  });

  it('reports operations without schemas and schemas without operations', () => {
    const document = documentWith(COLLECTION);

    expect(
      contractMismatches(document, TAG, {
        DeleteCollection: { response: COLLECTION_RESPONSE },
      }),
    ).toEqual([
      'UpdateCollection: operation of tag Collections without schemas',
      'DeleteCollection: not an operation of tag Collections',
    ]);
  });

  it('reports a response schema missing on either side', () => {
    const document = documentWith(COLLECTION);

    expect(contractMismatches(document, TAG, { UpdateCollection: {} })).toEqual(
      ['UpdateCollection response: no schema'],
    );
  });

  it('compares the accepted response apart from the other success response', () => {
    const pending: JsonSchemaNode = {
      type: 'object',
      required: ['id'],
      properties: { id: { type: 'string', format: 'uuid' } },
    };
    const document: OpenApiDocument = {
      paths: {
        '/api/internal/collections': {
          post: {
            operationId: 'CreateCollection',
            tags: [TAG],
            responses: {
              '201': {
                content: { 'application/json': { schema: COLLECTION } },
              },
              '202': { content: { 'application/json': { schema: pending } } },
            },
          },
        },
      },
      components: { schemas: {} },
    };

    expect(
      contractMismatches(document, TAG, {
        CreateCollection: {
          response: COLLECTION_RESPONSE,
          accepted: z.object({ id: z.uuid() }),
        },
      }),
    ).toEqual([]);
    expect(
      contractMismatches(document, TAG, {
        CreateCollection: { response: COLLECTION_RESPONSE },
      }),
    ).toEqual(['CreateCollection accepted response: no schema']);
  });
});
