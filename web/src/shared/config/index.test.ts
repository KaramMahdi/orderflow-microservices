import { describe, expect, it } from 'vitest'
import { config } from '.'

describe('the configuration', () => {
  it('calls the API on its own origin, below /api', () => {
    expect(config.api.baseUrl).toBe('http://api.test/api')
  })
})
