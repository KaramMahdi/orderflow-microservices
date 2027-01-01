import { effectScope, nextTick, ref } from 'vue'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { config } from '@/shared/config'
import { useTypingPause } from './useTypingPause'

const PAUSE = config.search.debounceMs

beforeEach(() => void vi.useFakeTimers())
afterEach(() => void vi.useRealTimers())

function startTyping() {
  const text = ref('')
  const onPause = vi.fn()
  const scope = effectScope()
  const typing = scope.run(() => useTypingPause(text, onPause))
  async function type(letters: string) {
    text.value = letters
    await nextTick()
  }
  return { type, onPause, scope, typing }
}

it('waits for a pause after the last letter', async () => {
  const { type, onPause } = startTyping()

  await type('t')
  vi.advanceTimersByTime(PAUSE - 1)
  await type('te')
  vi.advanceTimersByTime(PAUSE - 1)
  expect(onPause).not.toHaveBeenCalled()

  vi.advanceTimersByTime(1)
  expect(onPause).toHaveBeenCalledOnce()
})

it('does nothing after it was cancelled, or after the screen is gone', async () => {
  const { type, onPause, scope, typing } = startTyping()

  await type('t')
  typing?.cancel()
  vi.advanceTimersByTime(PAUSE)

  await type('te')
  scope.stop()
  vi.advanceTimersByTime(PAUSE)

  expect(onPause).not.toHaveBeenCalled()
})
