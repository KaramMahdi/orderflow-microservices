import { onScopeDispose, readonly, ref } from 'vue'

const SECOND = 1_000

/** Counts whole seconds down to zero. It looks at the clock, because a browser slows the timers of a hidden page down. */
export function useCountdown() {
  const secondsLeft = ref(0)
  let timer: ReturnType<typeof setInterval> | undefined

  function stop() {
    clearInterval(timer)
  }

  function start(seconds: number) {
    const end = Date.now() + seconds * SECOND
    stop()
    secondsLeft.value = seconds
    timer = setInterval(() => {
      secondsLeft.value = Math.max(0, Math.ceil((end - Date.now()) / SECOND))
      if (secondsLeft.value === 0) {
        stop()
      }
    }, SECOND)
  }

  onScopeDispose(stop)

  return { secondsLeft: readonly(secondsLeft), start }
}
