import { readonly, ref } from 'vue'

// One message for the whole website: a second error replaces the first one.
const isVisible = ref(false)
const correlationId = ref<string>()

/** An error of the API carries the id that its answer had, so that the user can report it. */
function readCorrelationId(error: unknown): string | undefined {
  return error instanceof Error &&
    'correlationId' in error &&
    typeof error.correlationId === 'string'
    ? error.correlationId
    : undefined
}

export function useUnexpectedError() {
  function show(error: unknown) {
    correlationId.value = readCorrelationId(error)
    isVisible.value = true
  }

  function hide() {
    isVisible.value = false
  }

  return { isVisible: readonly(isVisible), correlationId: readonly(correlationId), show, hide }
}
