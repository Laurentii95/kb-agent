import * as z from 'zod';
import {
  JSON_SCHEMA_NODE,
  JsonSchemaNode,
  OpenApiDocument,
  OpenApiOperation,
} from './openapi-document';
import { SchemaShape, toSchemaShape } from './schema-shape';

/**
 * The hand-written schemas of one operation, by role.
 */
export interface OperationSchemas {
  request?: z.ZodType;
  response?: z.ZodType;
  accepted?: z.ZodType;
}

const JSON_MEDIA_TYPE = 'application/json';
const SUCCESS_STATUS_PREFIX = '2';
const ACCEPTED_STATUS = '202';

/**
 * Compares the hand-written schemas of the operations of one tag with the OpenAPI document.
 *
 * @param document The OpenAPI document, authoritative for the contract.
 * @param tag The tag (backend route group) whose operations are compared.
 * @param operations The schemas of every operation of the tag, by operation id.
 * @returns One message per difference; empty when the schemas match the document.
 */
export function contractMismatches(
  document: OpenApiDocument,
  tag: string,
  operations: Record<string, OperationSchemas>,
): string[] {
  const documented = operationsOfTag(document, tag);
  const missing = [...documented.keys()]
    .filter((operationId) => operations[operationId] === undefined)
    .map(
      (operationId) =>
        `${operationId}: operation of tag ${tag} without schemas`,
    );
  const unknown = Object.keys(operations)
    .filter((operationId) => !documented.has(operationId))
    .map((operationId) => `${operationId}: not an operation of tag ${tag}`);
  const different = [...documented].flatMap(([operationId, operation]) => {
    const schemas = operations[operationId];
    return schemas === undefined
      ? []
      : operationMismatches(document, operationId, operation, schemas);
  });
  return [...missing, ...unknown, ...different];
}

function operationsOfTag(
  document: OpenApiDocument,
  tag: string,
): Map<string, OpenApiOperation> {
  const operations = Object.values(document.paths).flatMap((pathItem) =>
    Object.values(pathItem),
  );
  return new Map(
    operations
      .filter((operation) => operation.tags.includes(tag))
      .map((operation) => [operation.operationId, operation]),
  );
}

function operationMismatches(
  document: OpenApiDocument,
  operationId: string,
  operation: OpenApiOperation,
  schemas: OperationSchemas,
): string[] {
  const successResponse = Object.entries(operation.responses).find(
    ([status]) =>
      status.startsWith(SUCCESS_STATUS_PREFIX) && status !== ACCEPTED_STATUS,
  )?.[1];
  const acceptedResponse = operation.responses[ACCEPTED_STATUS];
  return [
    ...roleMismatches(
      document,
      `${operationId} request`,
      operation.requestBody?.content?.[JSON_MEDIA_TYPE]?.schema,
      schemas.request,
    ),
    ...roleMismatches(
      document,
      `${operationId} response`,
      successResponse?.content?.[JSON_MEDIA_TYPE]?.schema,
      schemas.response,
    ),
    ...roleMismatches(
      document,
      `${operationId} accepted response`,
      acceptedResponse?.content?.[JSON_MEDIA_TYPE]?.schema,
      schemas.accepted,
    ),
  ];
}

function roleMismatches(
  document: OpenApiDocument,
  path: string,
  documented: JsonSchemaNode | undefined,
  handWritten: z.ZodType | undefined,
): string[] {
  if (documented === undefined && handWritten === undefined) {
    return [];
  }
  if (documented === undefined || handWritten === undefined) {
    return [
      `${path}: ${documented === undefined ? 'not in the document' : 'no schema'}`,
    ];
  }
  const components = document.components.schemas;
  return shapeMismatches(
    path,
    toSchemaShape(documented, components),
    toSchemaShape(
      JSON_SCHEMA_NODE.parse(z.toJSONSchema(handWritten, { io: 'input' })),
      {},
    ),
  );
}

function shapeMismatches(
  path: string,
  documented: SchemaShape,
  handWritten: SchemaShape,
): string[] {
  const scalar = (['type', 'nullable', 'format'] as const)
    .filter((key) => documented[key] !== handWritten[key])
    .map(
      (key) =>
        `${path}: ${key} ${documented[key]} expected, ${handWritten[key]} found`,
    );
  const lists = (['enum', 'required'] as const)
    .filter(
      (key) =>
        (documented[key] ?? []).join() !== (handWritten[key] ?? []).join(),
    )
    .map(
      (key) =>
        `${path}: ${key} [${documented[key] ?? []}] expected, [${handWritten[key] ?? []}] found`,
    );
  return [
    ...scalar,
    ...lists,
    ...propertyMismatches(path, documented, handWritten),
    ...(documented.items !== undefined && handWritten.items !== undefined
      ? shapeMismatches(`${path}[]`, documented.items, handWritten.items)
      : []),
  ];
}

function propertyMismatches(
  path: string,
  documented: SchemaShape,
  handWritten: SchemaShape,
): string[] {
  const documentedProperties = documented.properties ?? {};
  const handWrittenProperties = handWritten.properties ?? {};
  const names = new Set([
    ...Object.keys(documentedProperties),
    ...Object.keys(handWrittenProperties),
  ]);
  return [...names].flatMap((name) => {
    const expected = documentedProperties[name];
    const actual = handWrittenProperties[name];
    if (expected === undefined || actual === undefined) {
      return [
        `${path}.${name}: ${expected === undefined ? 'not in the document' : 'missing'}`,
      ];
    }
    return shapeMismatches(`${path}.${name}`, expected, actual);
  });
}
