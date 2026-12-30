import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { ErrorCode } from '@/shared/api/errorCode'

// JavaScript, because the types of Node are a package that the website does not have.
const BACKEND_FILE = '../src/Domain.Shared.Layer/Errors/ErrorCode.cs'

/** Every member of the C# enum. One without a number becomes NaN, so it is noticed too. */
function readBackendCodes() {
  const [, members = ''] = readFileSync(BACKEND_FILE, 'utf8').split('{')
  return [...members.matchAll(/^\s*([A-Z]\w*)\s*(?:=\s*(\d+))?\s*,?\s*$/gm)].map(
    ([, name, number]) => [name, Number(number)],
  )
}

describe('the ErrorCode of the website', () => {
  it('has the names and the numbers of the backend, and no others', () => {
    const backendCodes = readBackendCodes()

    expect(backendCodes).not.toEqual([])
    expect(Object.entries(ErrorCode)).toEqual(backendCodes)
  })
})
