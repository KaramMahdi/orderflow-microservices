import { afterEach, describe, expect, it, vi } from 'vitest'
import { keepReturnPath, takeReturnPath, toReturnPath } from './returnPath'
import { readRoles } from './roles'
import { answerSilentCheck } from './silentCheck'

afterEach(() => {
  vi.restoreAllMocks()
  history.replaceState(null, '', '/')
})

describe('the way back after the sign-in', () => {
  it.each(['/', '/orders', '/orders/new?a=1#b'])('is the path %s of this website', (path) => {
    expect(toReturnPath(path)).toBe(path)
  })

  it.each([
    'https://evil.example/',
    '//evil.example/',
    '/\\evil.example/',
    'javascript:alert(1)',
    'orders',
    '',
    null,
    undefined,
    ['/orders'],
  ])('is the start page instead of %j', (value) => {
    expect(toReturnPath(value)).toBe('/')
  })

  it('is kept for one use', () => {
    keepReturnPath('/orders')

    expect(takeReturnPath()).toBe('/orders')
    expect(takeReturnPath()).toBe('/')
  })

  it('is the start page when the browser blocks the storage', () => {
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new DOMException('Blocked', 'SecurityError')
    })
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => {
      throw new DOMException('Blocked', 'SecurityError')
    })

    expect(() => keepReturnPath('/orders')).not.toThrow()
    expect(takeReturnPath()).toBe('/')
  })
})

describe('the roles of a token', () => {
  it('are only the roles of the system', () => {
    expect(readRoles(['offline_access', 'Manager', 'Customer', 'admin'])).toEqual([
      'Manager',
      'Customer',
    ])
  })

  it.each([undefined, null, 'Admin', { Admin: true }])('are none for the claim %j', (claim) => {
    expect(readRoles(claim)).toEqual([])
  })
})

describe('the hidden frame of the silent check', () => {
  it('passes its address on to its own website only, and starts nothing', () => {
    const postMessage = vi.fn()
    vi.spyOn(window, 'parent', 'get').mockReturnValue({ postMessage } as unknown as Window)
    history.replaceState(null, '', '/callback#state=1&code=2')

    expect(answerSilentCheck()).toBe(true)
    expect(postMessage).toHaveBeenCalledExactlyOnceWith(
      `${location.origin}/callback#state=1&code=2`,
      location.origin,
    )
  })

  it('is not confused with the page itself, or with another page in a frame', () => {
    history.replaceState(null, '', '/callback')
    expect(answerSilentCheck()).toBe(false)

    history.replaceState(null, '', '/')
    vi.spyOn(window, 'parent', 'get').mockReturnValue({} as Window)
    expect(answerSilentCheck()).toBe(false)
  })
})
