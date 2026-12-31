import { ESLint } from 'eslint'
import { beforeAll, describe, expect, it } from 'vitest'

const eslint = new ESLint()
const TEXT_RULES = ['vue/no-bare-strings-in-template', 'vue/no-restricted-syntax']

/** The rules that a script breaks. */
async function findRequests(code: string, filePath: string) {
  const [result] = await eslint.lintText(code, { filePath })
  return (result?.messages ?? []).map((message) => message.ruleId)
}

/** The rules against hard-coded text that a template breaks, with the real configuration of the website. */
async function findHardCodedText(template: string) {
  const code = `<script setup lang="ts"></script>\n\n<template>\n  ${template}\n</template>\n`
  const [result] = await eslint.lintText(code, { filePath: 'src/features/Sample.vue' })
  return (result?.messages ?? [])
    .map((message) => message.ruleId ?? `not linted: ${message.message}`)
    .filter((rule) => TEXT_RULES.includes(rule) || rule.startsWith('not linted'))
}

// The first file that ESLint reads also loads the configuration and TypeScript. While every test file runs, that takes longer
// than the time of one test.
beforeAll(async () => {
  await eslint.lintText('', { filePath: 'src/sample.ts' })
}, 60_000)

describe('a visible text that is written into a template', () => {
  it.each([
    ['English text', '<p>Hello</p>'],
    ['Arabic text', '<p>مرحبا</p>'],
    ['a label for screen readers', '<div aria-label="Close" />'],
    ['the text of an image', '<img src="/a.png" alt="Product" />'],
    ['the label of a Vuetify field', '<VTextField label="Name" />'],
    ['the text of a Vuetify button', '<VBtn text="Save" />'],
    ['a string in an expression', "<p>{{ 'Hello' }}</p>"],
    ['a template string in an expression', '<p>{{ `Hello` }}</p>'],
    ['a choice between two strings', "<p>{{ isOpen ? 'Open' : 'Closed' }}</p>"],
    ['a bound string', `<VTextField :label="'Name'" />`],
    ['a bound choice', `<VTextField :label="isNew ? 'New name' : 'Name'" />`],
  ])('fails the lint: %s', async (_, template) => {
    expect(await findHardCodedText(template)).not.toEqual([])
  })

  it.each([
    ['a translated text', "<p>{{ t('app.name') }}</p>"],
    ['a translated label', `<VTextField :label="t('app.name')" />`],
    ['a key that is chosen', "<p>{{ t(isOpen ? 'a.open' : 'a.closed') }}</p>"],
    ['a value that nobody reads', '<VBtn color="primary" />'],
    ['a bound value that nobody reads', `<VBtn :color="isOpen ? 'primary' : 'error'" />`],
  ])('is not confused with %s', async (_, template) => {
    expect(await findHardCodedText(template)).toEqual([])
  })
})

it('HTML from a text fails the lint', async () => {
  const code =
    '<script setup lang="ts">\nconst name = \'\'\n</script>\n\n<template><p v-html="name" /></template>\n'
  const [result] = await eslint.lintText(code, { filePath: 'src/features/Sample.vue' })

  expect(result?.messages.map(({ ruleId }) => ruleId)).toContain('vue/no-v-html')
})

describe('a request outside the one HTTP layer', () => {
  it.each([
    ["void fetch('/api/orders')", 'no-restricted-globals'],
    ["void window.fetch('/api/orders')", 'no-restricted-properties'],
    ["void globalThis.fetch('/api/orders')", 'no-restricted-properties'],
    ['export const request = new XMLHttpRequest()', 'no-restricted-globals'],
  ])('fails the lint: %s', async (code, rule) => {
    expect(await findRequests(`${code}\n`, 'src/features/sample.ts')).toEqual([rule])
  })

  it('is allowed in the HTTP layer', async () => {
    expect(await findRequests("void fetch('/api')\n", 'src/shared/api/http.ts')).toEqual([])
  })
})
