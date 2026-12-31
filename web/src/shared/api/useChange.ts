import { useMutation, useQueryClient } from '@tanstack/vue-query'
import { watch } from 'vue'
import { useCountdown } from '../ui/useCountdown'
import { ApiError } from './ApiError'

interface ChangeOptions<TInput, TResult> {
  /** Two changes with the same name never run at the same time. */
  name: string
  send: (input: TInput) => Promise<TResult>
  /** For the cache. It also runs when the user has left the screen before the answer. */
  onSuccess?: (result: TResult) => void
  /** For a change that may have done something although it failed. Also after the user has left. */
  onFailure?: () => void
}

/**
 * Sends a change to the API, such as an order. A second click does nothing until the answer is there, and neither does a click
 * during the time that the API asks to wait after a 429.
 */
export function useChange<TInput, TResult>({
  name,
  send,
  onSuccess,
  onFailure,
}: ChangeOptions<TInput, TResult>) {
  const queryClient = useQueryClient()
  const { secondsLeft, start } = useCountdown()
  const mutationKey = [name]
  const { mutate, reset, data, error, isPending, isSuccess } = useMutation({
    mutationKey,
    mutationFn: (input: TInput) => send(input),
    onSuccess: (result) => onSuccess?.(result),
    onError: () => onFailure?.(),
  })

  function run(input: TInput) {
    // Not `isPending`: it changes a moment after the first click, and the second one of a double click is faster.
    if (secondsLeft.value > 0 || queryClient.isMutating({ mutationKey }) > 0) {
      return
    }
    mutate(input, {
      onError: (failure) => {
        if (failure instanceof ApiError && failure.retryAfterSeconds) {
          start(failure.retryAfterSeconds)
        }
      },
    })
  }

  // The message "wait a moment" is no longer true.
  watch(secondsLeft, (seconds) => {
    if (seconds === 0) {
      reset()
    }
  })

  return { run, reset, data, error, isPending, isSuccess, secondsLeft }
}
