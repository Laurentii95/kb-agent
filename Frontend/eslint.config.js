// @ts-check
const path = require('node:path');
const eslint = require('@eslint/js');
const { defineConfig } = require('eslint/config');
const tseslint = require('typescript-eslint');
const angular = require('angular-eslint');
const boundaries = require('eslint-plugin-boundaries');
const { importX } = require('eslint-plugin-import-x');
const kbAgent = require('./eslint-rules/member-call-hierarchy');

const RESOLVER = { [path.join(__dirname, 'eslint-resolver.js')]: {} };

const ALLOWED_LIBRARY_TYPES = {
  feature: ['feature', 'ui', 'data-access', 'util'],
  ui: ['ui', 'util'],
  'data-access': ['data-access', 'util'],
  util: ['util'],
};

const MAX_DEPTH = 3;

module.exports = defineConfig([
  { ignores: ['dist/', 'out-tsc/', '.angular/', 'coverage/'] },
  {
    files: ['**/*.ts'],
    extends: [
      eslint.configs.recommended,
      tseslint.configs.recommended,
      tseslint.configs.stylistic,
      angular.configs.tsRecommended,
    ],
    processor: angular.processInlineTemplates,
    plugins: { boundaries, 'import-x': importX, 'kb-agent': kbAgent },
    settings: {
      'import-x/resolver': RESOLVER,
      'import-x/extensions': ['.ts', '.js'],
      'import-x/parsers': { '@typescript-eslint/parser': ['.ts'] },
      'import/resolver': RESOLVER,
      'boundaries/elements': [
        { type: 'app', pattern: 'apps/*', capture: ['name'] },
        {
          type: 'lib',
          pattern: 'libs/*/*/*',
          capture: ['scope', 'type', 'name'],
        },
      ],
    },
    rules: {
      '@angular-eslint/component-selector': [
        'error',
        { type: 'element', prefix: 'kb', style: 'kebab-case' },
      ],
      '@angular-eslint/directive-selector': [
        'error',
        { type: 'attribute', prefix: 'kb', style: 'camelCase' },
      ],
      '@angular-eslint/component-class-suffix': 'error',
      '@angular-eslint/directive-class-suffix': 'error',
      '@angular-eslint/component-max-inline-declarations': [
        'error',
        { template: 0, styles: 0, animations: 0 },
      ],
      '@angular-eslint/prefer-signals': 'error',
      '@angular-eslint/prefer-output-emitter-ref': 'error',
      '@angular-eslint/prefer-host-metadata-property': 'error',
      '@angular-eslint/prefer-inject': 'off',
      '@angular-eslint/prefer-on-push-component-change-detection': 'off',
      '@typescript-eslint/explicit-member-accessibility': [
        'error',
        { accessibility: 'explicit', overrides: { constructors: 'no-public' } },
      ],
      '@typescript-eslint/naming-convention': [
        'error',
        {
          selector: [
            'classProperty',
            'classMethod',
            'parameterProperty',
            'accessor',
          ],
          modifiers: ['private'],
          format: ['camelCase'],
          leadingUnderscore: 'require',
        },
        {
          selector: [
            'classProperty',
            'classMethod',
            'parameterProperty',
            'accessor',
          ],
          modifiers: ['public'],
          format: null,
          leadingUnderscore: 'forbid',
        },
        {
          selector: [
            'classProperty',
            'classMethod',
            'parameterProperty',
            'accessor',
          ],
          modifiers: ['protected'],
          format: null,
          leadingUnderscore: 'forbid',
        },
      ],
      '@typescript-eslint/member-ordering': 'error',
      'kb-agent/member-call-hierarchy': 'error',
      '@typescript-eslint/no-explicit-any': 'error',
      '@typescript-eslint/no-non-null-assertion': 'error',
      '@typescript-eslint/no-unused-vars': 'error',
      'max-depth': ['error', MAX_DEPTH],
      'import-x/no-cycle': 'error',
      'boundaries/dependencies': [
        'error',
        {
          default: 'disallow',
          policies: [
            {
              from: { element: { type: 'app' } },
              allow: { to: { element: { type: 'lib' } } },
            },
            ...Object.entries(ALLOWED_LIBRARY_TYPES).map(
              ([type, allowedTypes]) => ({
                from: { element: { type: 'lib', captured: { type } } },
                allow: {
                  to: {
                    element: {
                      type: 'lib',
                      captured: {
                        type: allowedTypes,
                        scope: ['{{ from.captured.scope }}', 'shared'],
                      },
                    },
                  },
                },
              }),
            ),
            {
              from: {
                element: { type: 'lib', captured: { type: '!data-access' } },
              },
              disallow: {
                to: {
                  element: {
                    type: 'lib',
                    captured: {
                      scope: 'shared',
                      type: 'data-access',
                      name: 'api',
                    },
                  },
                },
              },
              message:
                'Only data-access libraries may use the generated API client',
            },
          ],
        },
      ],
    },
  },
  {
    files: ['**/*.html'],
    ignores: ['apps/*/src/index.html'],
    extends: [
      angular.configs.templateRecommended,
      angular.configs.templateAccessibility,
    ],
    rules: {
      '@angular-eslint/template/prefer-control-flow': 'error',
      '@angular-eslint/template/no-any': 'error',
      '@angular-eslint/template/no-non-null-assertion': 'error',
    },
  },
]);
