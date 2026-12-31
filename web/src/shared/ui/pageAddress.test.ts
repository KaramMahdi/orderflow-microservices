import { describe, expect, it } from 'vitest'
import { readPage } from './pageAddress'

describe('the page in an address', () => {
  it.each([
    ['7', 7],
    ['999999999', 999_999_999],
    [['3', '4'], 3],
    [undefined, 1],
    [null, 1],
    ['', 1],
    ['0', 1],
    ['-2', 1],
    ['1.5', 1],
    ['two', 1],
    ['9999999999', 1],
  ])('%j is page %i', (page, expected) => {
    expect(readPage(page === undefined ? {} : { page })).toBe(expected)
  })
})
