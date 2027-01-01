import { describe, expect, it } from 'vitest'
import { ar as vuetifyAr, en as vuetifyEn } from 'vuetify/locale'
import ar from '@/shared/i18n/messages/ar.json'
import en from '@/shared/i18n/messages/en.json'
import { textsOf } from './messageTexts'

const sources = import.meta.glob<string>(
  ['../src/**/*.{ts,vue}', '!**/*.test.ts', '!**/generated/**'],
  {
    query: '?raw',
    import: 'default',
    eager: true,
  },
)
const code = Object.values(sources).join('\n')

const groups = Object.keys(en).join('|')
/** A key as a text of its own, wherever it is: in a call of `t`, in a list, in the meta of a route, or in an attribute. */
const usedKeys = [
  ...code.matchAll(new RegExp(`(?:'|keypath=")((?:${groups})\\.[\\w.]+)['"]`, 'g')),
].map(([, key = '']) => key)
/** The start of a key whose end is a value, such as `language.${other}`. */
const usedStarts = [
  ...code.matchAll(new RegExp(`\`((?:${groups})\\.(?:\\w+\\.)*)\\$\\{`, 'g')),
].map(([, start = '']) => start)
const kitKeys = [...code.matchAll(/'\$vuetify\.([\w.]+)'/g)].map(([, key = '']) => key)

describe.each([
  ['English', en, vuetifyEn],
  ['Arabic', ar, vuetifyAr],
])('the %s texts', (_, messages, kitMessages) => {
  const keys = textsOf(messages).map(([key]) => key)

  it('have every key that the code uses', () => {
    expect(usedKeys.length).toBeGreaterThan(50)
    expect(usedKeys.filter((key) => !keys.includes(key))).toEqual([])
    expect(usedStarts.filter((start) => !keys.some((key) => key.startsWith(start)))).toEqual([])
  })

  it('have no key that the code does not use', () => {
    const isUsed = (key: string) =>
      usedKeys.includes(key) || usedStarts.some((start) => key.startsWith(start))

    expect(keys.filter((key) => !isUsed(key))).toEqual([])
  })

  it('of the kit have every key that the code uses', () => {
    const existing = textsOf(kitMessages).map(([key]) => key)

    expect(kitKeys).not.toEqual([])
    expect(kitKeys.filter((key) => !existing.includes(key))).toEqual([])
  })
})
