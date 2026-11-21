// @ts-check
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
