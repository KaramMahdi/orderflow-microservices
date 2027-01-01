import { afterEach, describe, expect, it } from 'vitest'
import { createOrderFlowI18n } from '@/shared/i18n'
import { ApiError } from './ApiError'
import { ErrorCode } from './errorCode'
import { errorText } from './errorText'

afterEach(() => {
  localStorage.clear()
})

function textIn(language: 'en' | 'ar', error: unknown) {
  const { t, locale } = createOrderFlowI18n().global
  locale.value = language
  return errorText(error, t)
}

describe('the text of an error', () => {
  it('is the message of the API when there is one', () => {
    const error = new ApiError({ code: ErrorCode.Conflict, message: 'نفد المخزون' })

    expect(textIn('ar', error)).toBe('نفد المخزون')
  })

  it.each(Object.entries(ErrorCode))(
    'is our own text for %s without a message, in both languages',
    (_, code) => {
      const english = textIn('en', new ApiError({ code }))
      const arabic = textIn('ar', new ApiError({ code }))

      expect(english).toMatch(/^[A-Z][a-z]/)
      expect(english).not.toContain('errors.')
      expect(arabic).toMatch(/^[\u0600-\u06FF]/)
    },
  )

  it('is different for every code', () => {
    const texts = Object.values(ErrorCode).map((code) => textIn('en', new ApiError({ code })))

    expect(new Set(texts).size).toBe(texts.length)
  })

  it('says that the server did not answer when there is no code', () => {
    expect(textIn('en', new ApiError({}))).toBe(
      'The server did not answer. Check your connection and try again.',
    )
  })

  it('is the general text for an error that is not from the API, never its own message', () => {
    expect(textIn('en', new Error('x is undefined'))).toBe(
      'Something went wrong. Please try again later.',
    )
  })
})
