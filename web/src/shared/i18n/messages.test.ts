import { describe, expect, it } from 'vitest'
import ar from './messages/ar.json'
import en from './messages/en.json'

/** Every text with its full key, however deep it is. */
function textsOf(messages: object, prefix = ''): [key: string, text: string][] {
  return Object.entries(messages).flatMap(([key, value]) =>
    typeof value === 'object'
      ? textsOf(value, `${prefix}${key}.`)
      : [[`${prefix}${key}`, String(value)] satisfies [string, string]],
  )
}

function keysOf(messages: object) {
  return textsOf(messages).map(([key]) => key)
}

describe('the messages', () => {
  it('have the same keys in Arabic and in English', () => {
    expect(keysOf(ar).sort()).toEqual(keysOf(en).sort())
  })

  it('are never empty', () => {
    const empty = [...textsOf(ar), ...textsOf(en)].filter(([, text]) => !text.trim())

    expect(empty).toEqual([])
  })
})
