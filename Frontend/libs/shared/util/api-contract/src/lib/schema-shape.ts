import { JsonSchemaNode } from './openapi-document';

/**
 * The comparable shape of a schema: what a client relies on when it reads or sends the data.
 */
export interface SchemaShape {
  type: string;
  nullable: boolean;
  format?: string;
  enum?: string[];
  properties?: Record<string, SchemaShape>;
  required?: string[];
  items?: SchemaShape;
}

const NULL_TYPE = 'null';
const STRING_TYPE = 'string';
const NUMERIC_TYPES = ['integer', 'number'];
const COMPARED_FORMATS = ['uuid', 'date-time', 'date', 'email', 'uri'];
const COMPONENT_REFERENCE_PREFIX = '#/components/schemas/';

/**
 * Reduces a JSON schema to its comparable shape, resolving references to component schemas.
 *
 * @param node The schema to reduce.
 * @param components The component schemas its references point to.
 * @returns The shape of the schema.
 */
export function toSchemaShape(
  node: JsonSchemaNode,
  components: Record<string, JsonSchemaNode>,
): SchemaShape {
  if (node.$ref !== undefined) {
    return toSchemaShape(resolveReference(node.$ref, components), components);
  }
  const alternatives = node.anyOf ?? node.oneOf;
  if (alternatives !== undefined) {
    return shapeOfNullableAlternative(alternatives, components);
  }
  return shapeOfNode(node, components);
}

function resolveReference(
  reference: string,
  components: Record<string, JsonSchemaNode>,
): JsonSchemaNode {
  const resolved =
    components[reference.replace(COMPONENT_REFERENCE_PREFIX, '')];
  if (resolved === undefined) {
    throw new Error(`Unresolved schema reference: ${reference}`);
  }
  return resolved;
}

function shapeOfNullableAlternative(
  alternatives: JsonSchemaNode[],
  components: Record<string, JsonSchemaNode>,
): SchemaShape {
  const nonNull = alternatives.filter(
    (alternative) => alternative.type !== NULL_TYPE,
  );
  const [single] = nonNull;
  if (single === undefined || nonNull.length > 1) {
    throw new Error(
      'Only a schema or a nullable schema can be compared, not a union',
    );
  }
  return {
    ...toSchemaShape(single, components),
    nullable: nonNull.length < alternatives.length,
  };
}

function shapeOfNode(
  node: JsonSchemaNode,
  components: Record<string, JsonSchemaNode>,
): SchemaShape {
  const types = typesOf(node);
  const enumValues = node.enum?.filter((value) => value !== null).map(String);
  const nullable =
    types.includes(NULL_TYPE) || (node.enum?.includes(null) ?? false);
  const type = mainType(
    types.filter((candidate) => candidate !== NULL_TYPE),
    enumValues,
  );
  return {
    type,
    nullable,
    ...(node.format !== undefined && COMPARED_FORMATS.includes(node.format)
      ? { format: node.format }
      : {}),
    ...(enumValues !== undefined ? { enum: [...enumValues].sort() } : {}),
    ...(node.properties !== undefined
      ? { properties: shapeOfProperties(node.properties, components) }
      : {}),
    ...(node.required !== undefined
      ? { required: [...node.required].sort() }
      : {}),
    ...(node.items !== undefined
      ? { items: toSchemaShape(node.items, components) }
      : {}),
  };
}

function typesOf(node: JsonSchemaNode): string[] {
  if (node.type === undefined) {
    return [];
  }
  return Array.isArray(node.type) ? node.type : [node.type];
}

function mainType(types: string[], enumValues: string[] | undefined): string {
  const numeric = types.find((type) => NUMERIC_TYPES.includes(type));
  if (numeric !== undefined) {
    return numeric;
  }
  const [single] = types;
  if (single === undefined) {
    return enumValues !== undefined ? STRING_TYPE : 'any';
  }
  return single;
}

function shapeOfProperties(
  properties: Record<string, JsonSchemaNode>,
  components: Record<string, JsonSchemaNode>,
): Record<string, SchemaShape> {
  return Object.fromEntries(
    Object.entries(properties).map(([name, property]) => [
      name,
      toSchemaShape(property, components),
    ]),
  );
}
