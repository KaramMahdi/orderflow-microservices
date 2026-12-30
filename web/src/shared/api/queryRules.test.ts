import { describe, expect, it } from 'vitest'
import { ApiError } from './ApiError'
import { ErrorCode } from './errorCode'
import { shouldRetryRead } from './queryRules'

describe('a read that failed', () => {
  it.each([
    ['no answer', undefined],
    ['500', ErrorCode.InternalServerError],
    ['503', ErrorCode.ServiceUnavailable],
  ])('is tried two more times after %s', (_, code) => {
    const error = new ApiError({ code })

    expect([0, 1, 2].map((failures) => shouldRetryRead(failures, error))).toEqual([
      true,
      true,
      false,
    ])
  })

  it.each(Object.values(ErrorCode).filter((code) => code < 500))(
    'is not tried again after %i',
    (code) => {
      expect(shouldRetryRead(0, new ApiError({ code }))).toBe(false)
    },
  )

  it('is not tried again after a mistake in our own code', () => {
    expect(shouldRetryRead(0, new TypeError('x is undefined'))).toBe(false)
  })
})
