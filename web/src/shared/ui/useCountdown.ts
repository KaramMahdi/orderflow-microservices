import { onScopeDispose, readonly, ref } from 'vue'

const SECOND = 1_000

/** Counts whole seconds down to zero. It looks at the clock, because a browser slows the timers of a hidden page down. */
export function useCountdown() {
  const secondsLeft = ref(0)
  let end = 0
  let timer: ReturnType<typeof setTimeout> | undefined

  function stop() {
    clearTimeout(timer)
  }

  /** Waits for the next whole second of the clock. A timer can come a moment too early, and then only that moment is left to wait. */
  function tick() {
    const left = end - Date.now()
    secondsLeft.value = Math.max(0, Math.ceil(left / SECOND))
    if (secondsLeft.value > 0) {
      timer = setTimeout(tick, left - (secondsLeft.value - 1) * SECOND)
    }
  }

  function start(seconds: number) {
    stop()
    end = Date.now() + seconds * SECOND
    tick()
  }

  onScopeDispose(stop)

  return { secondsLeft: readonly(secondsLeft), start }
}
