import { afterEach, describe, expect, it, vi } from 'vitest'
import { readStoredLanguage, storeLanguage } from './languageStorage'

afterEach(() => vi.restoreAllMocks())

describe('the stored language', () => {
  it('is English on a first visit', () => {
    expect(readStoredLanguage()).toBe('en')
  })

  it('is the last choice of the user', () => {
    storeLanguage('ar')

    expect(readStoredLanguage()).toBe('ar')
  })

  it.each(['fr', '', 'toString'])('is English when the stored value is "%s"', (value) => {
    storeLanguage('ar')
    localStorage.setItem(localStorage.key(0) ?? '', value)

    expect(readStoredLanguage()).toBe('en')
  })

  it('is English when the browser blocks the storage', () => {
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => {
      throw new DOMException('blocked', 'SecurityError')
    })

    expect(readStoredLanguage()).toBe('en')
  })

  it('does not stop the page when the browser refuses to store it', () => {
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new DOMException('blocked', 'SecurityError')
    })

    expect(() => storeLanguage('ar')).not.toThrow()
  })
})
