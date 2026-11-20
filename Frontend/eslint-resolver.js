// @ts-check
// Import resolver shared by eslint-plugin-boundaries and eslint-plugin-import-x: the import-x
// node resolver, reading the `#kb-agent/*` aliases from tsconfig.json. It is a file loaded by path,
// exposed with the legacy resolver interface (version 2), because eslint-plugin-boundaries reads only
// the legacy `import/resolver` setting, which takes names and paths, not resolver objects.
const path = require('node:path');
const { createNodeResolver } = require('eslint-plugin-import-x');

const nodeResolver = createNodeResolver({
  extensions: ['.ts', '.js', '.mjs', '.cjs', '.json'],
  tsconfig: { configFile: path.join(__dirname, 'tsconfig.json') },
});

module.exports = {
  interfaceVersion: 2,
  /**
   * Resolves an import to a file.
   *
   * @param {string} source The imported module, as written in the import.
   * @param {string} file The importing file.
   * @returns {{ found: boolean, path?: string | null }} The resolved file, if found.
   */
  resolve: (source, file) => nodeResolver.resolve(source, file),
};
