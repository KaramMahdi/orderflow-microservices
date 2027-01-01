import { describe, expect, it } from 'vitest'
import { useUnexpectedError } from './useUnexpectedError'

const { isVisible, correlationId, show, hide } = useUnexpectedError()

function errorWith(id: unknown) {
  return Object.assign(new Error('failed'), { correlationId: id })
}

describe('useUnexpectedError', () => {
  it('shows an error until it is hidden', () => {
    show(new Error('failed'))
    expect(isVisible.value).toBe(true)

    hide()
    expect(isVisible.value).toBe(false)
  })

  it('does not keep the correlation id of the error before', () => {
    show(errorWith('id-1'))
    expect(correlationId.value).toBe('id-1')

    show(new Error('without an id'))
    expect(correlationId.value).toBeUndefined()
  })

  it.each([[errorWith(42)], ['a text'], [null], [undefined]])(
    'has no correlation id for %s',
    (error) => {
      show(error)

      expect(isVisible.value).toBe(true)
      expect(correlationId.value).toBeUndefined()
    },
  )
})
