import { ESLint } from 'eslint'
import { describe, expect, it } from 'vitest'

const eslint = new ESLint()
const TEXT_RULES = ['vue/no-bare-strings-in-template', 'vue/no-restricted-syntax']

/** The rules against hard-coded text that a template breaks, with the real configuration of the website. */
async function findHardCodedText(template: string) {
  const code = `<script setup lang="ts"></script>\n\n<template>\n  ${template}\n</template>\n`
  const [result] = await eslint.lintText(code, { filePath: 'src/features/Sample.vue' })
  return (result?.messages ?? [])
    .map((message) => message.ruleId ?? `not linted: ${message.message}`)
    .filter((rule) => TEXT_RULES.includes(rule) || rule.startsWith('not linted'))
}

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
