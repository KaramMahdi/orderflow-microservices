import { watch, type Ref } from 'vue'
import { config } from '../config'

/** Calls `onPause` a moment after the last letter, not with every one. */
export function useTypingPause(text: Ref<string>, onPause: () => void) {
  let timer: ReturnType<typeof setTimeout> | undefined

  function cancel() {
    clearTimeout(timer)
  }

  watch(text, (_, __, onCleanup) => {
    timer = setTimeout(onPause, config.search.debounceMs)
    onCleanup(cancel)
  })

  return { cancel }
}
