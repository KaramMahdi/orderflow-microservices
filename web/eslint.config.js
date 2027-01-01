import { defineConfig, globalIgnores } from 'eslint/config'
import pluginVue from 'eslint-plugin-vue'
import tseslint from 'typescript-eslint'

// The attributes and props whose value the user reads or hears, in HTML and in Vuetify.
const TEXT_ATTRIBUTES = [
  'alt',
  'aria-description',
  'aria-label',
  'aria-placeholder',
  'aria-roledescription',
  'aria-valuetext',
  'error-messages',
  'hint',
  'label',
  'messages',
  'no-data-text',
  'placeholder',
  'prefix',
  'subtitle',
  'suffix',
  'text',
  'title',
]

// Where a template shows the value of an expression: {{ ... }} and a bound attribute from the list above.
const TEXT_EXPRESSIONS = [
  'VElement > VExpressionContainer',
  `VAttribute[directive=true][key.argument.name=/^(${TEXT_ATTRIBUTES.join('|')})$/] > VExpressionContainer`,
]

// Only the one HTTP layer sends requests (ADR-0036).
const REQUEST_MESSAGE = 'Call an operation of the generated client in src/shared/api.'

export default defineConfig([
  globalIgnores(['dist/', 'test-results/', 'src/shared/api/generated/']),

  tseslint.configs.strict,

  {
    ignores: ['src/shared/api/http.ts'],
    rules: {
      'no-restricted-globals': [
        'error',
        ...['fetch', 'XMLHttpRequest'].map((name) => ({ name, message: REQUEST_MESSAGE })),
      ],
      'no-restricted-properties': [
        'error',
        ...['window', 'globalThis'].map((object) => ({
          object,
          property: 'fetch',
          message: REQUEST_MESSAGE,
        })),
      ],
    },
  },

  // Every rule of the Vue style guide, as an error. Prettier does the layout.
  pluginVue.configs['flat/recommended-error'],
  { rules: pluginVue.configs['no-layout-rules'].rules },

  {
    files: ['**/*.vue'],
    languageOptions: {
      parserOptions: { parser: tseslint.parser },
    },
    rules: {
      'vue/block-lang': ['error', { script: { lang: 'ts' } }],
      'vue/component-api-style': ['error', ['script-setup']],
      'vue/define-props-declaration': ['error', 'type-based'],
      'vue/define-emits-declaration': ['error', 'type-based'],
      // Texts come from vue-i18n. The first rule sees plain text, the second one a string inside an expression.
      'vue/no-bare-strings-in-template': ['error', { attributes: { '/.+/': TEXT_ATTRIBUTES } }],
      'vue/no-restricted-syntax': [
        'error',
        ...TEXT_EXPRESSIONS.flatMap((expression) =>
          ['Literal', 'TemplateLiteral', 'ConditionalExpression > Literal'].map((text) => ({
            selector: `${expression} > ${text}`,
            message: 'A visible text is a key of vue-i18n.',
          })),
        ),
      ],
      // The components of Vuetify are imported by hand: without the import, the page shows an empty element.
      'vue/no-undef-components': ['error', { ignorePatterns: ['RouterLink', 'RouterView'] }],
    },
  },
])
