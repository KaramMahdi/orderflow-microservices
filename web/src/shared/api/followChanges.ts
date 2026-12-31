import { config } from '../config'
import { isTemporary } from './queryRules'

interface ReadState<TData> {
  data: TData | undefined
  error: Error | null
}

/**
 * The options of a query whose data can still change without the user. It asks again until nothing can change. TanStack Query does not
 * ask while the page is hidden, and asks at once when the user comes back. When the user leaves the screen it stops, and cancels the
 * request that is on its way.
 */
export function followChanges<TData>(canChange: (data: TData) => boolean) {
  return {
    // An older answer is shown while a new one is on its way, but it never replaces the question.
    staleTime: 0,
    refetchInterval: ({ state: { data, error } }: { state: ReadState<TData> }) =>
      data !== undefined && canChange(data) && (!error || isTemporary(error))
        ? config.polling.statusMs
        : false,
  }
}
