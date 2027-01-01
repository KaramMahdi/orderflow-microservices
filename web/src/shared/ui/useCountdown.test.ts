import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { effectScope } from 'vue'
import { useCountdown } from './useCountdown'

describe('the countdown', () => {
  let scope: ReturnType<typeof effectScope>

  function countdown() {
    const result = scope.run(useCountdown)
    if (!result) {
      throw new Error('The scope has ended.')
    }
    return result
  }

  beforeEach(() => {
    vi.useFakeTimers()
    scope = effectScope()
  })

  afterEach(() => {
    scope.stop()
    vi.useRealTimers()
  })

  it('counts every second down to zero, and then stops', () => {
    const { secondsLeft, start } = countdown()
    expect(secondsLeft.value).toBe(0)

    start(3)

    const seen = [secondsLeft.value]
    for (let second = 0; second < 4; second += 1) {
      vi.advanceTimersByTime(1_000)
      seen.push(secondsLeft.value)
    }
    expect(seen).toEqual([3, 2, 1, 0, 0])
    expect(vi.getTimerCount()).toBe(0)
  })

  it('is right again after the browser has held the page up', () => {
    const { secondsLeft, start } = countdown()
    start(60)

    vi.setSystemTime(Date.now() + 40_000)
    vi.advanceTimersByTime(1_000)

    expect(secondsLeft.value).toBe(19)
  })

  it('does not stay a second longer when a timer comes a moment too early', () => {
    const { secondsLeft, start } = countdown()
    start(2)

    vi.setSystemTime(Date.now() - 1)
    vi.advanceTimersByTime(2_001)

    expect(secondsLeft.value).toBe(0)
    expect(vi.getTimerCount()).toBe(0)
  })

  it('starts again with a new number', () => {
    const { secondsLeft, start } = countdown()
    start(60)
    vi.advanceTimersByTime(1_000)

    start(5)
    vi.advanceTimersByTime(1_000)

    expect(secondsLeft.value).toBe(4)
    expect(vi.getTimerCount()).toBe(1)
  })

  it('ends with the component that uses it', () => {
    countdown().start(60)

    scope.stop()

    expect(vi.getTimerCount()).toBe(0)
  })
})
