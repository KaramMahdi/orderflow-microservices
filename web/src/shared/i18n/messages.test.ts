import { describe, expect, it } from 'vitest'
import { textsOf } from '../../../test/messageTexts'
import ar from './messages/ar.json'
import en from './messages/en.json'

/** The name of the website, its place in a title, and the names of the languages, each in its own language. */
const SAME_IN_BOTH = ['app.name', 'app.pageTitle', 'language.en', 'language.ar']

const arabic = new Map(textsOf(ar))
const english = new Map(textsOf(en))

function placeholdersOf(text: string) {
  return [...text.matchAll(/\{\w+\}/g)].map(([placeholder]) => placeholder).sort()
}

describe('the messages', () => {
  it('have the same keys in Arabic and in English', () => {
    expect([...arabic.keys()].sort()).toEqual([...english.keys()].sort())
  })

  it('are never empty', () => {
    const empty = [...arabic, ...english].filter(([, text]) => !text.trim())

    expect(empty).toEqual([])
  })

  it('are translated: an Arabic text has Arabic letters, and an English one has none', () => {
    const isArabic = ([, text]: [string, string]) => /\p{Script=Arabic}/u.test(text)
    const isOwn = ([key]: [string, string]) => !SAME_IN_BOTH.includes(key)

    expect([...arabic].filter(isOwn).filter((entry) => !isArabic(entry))).toEqual([])
    expect([...english].filter(isOwn).filter(isArabic)).toEqual([])
  })

  it('have the same placeholders in both languages, so no value is lost', () => {
    const different = [...english].filter(
      ([key, text]) => placeholdersOf(text).join() !== placeholdersOf(arabic.get(key) ?? '').join(),
    )

    expect(different).toEqual([])
  })
})
