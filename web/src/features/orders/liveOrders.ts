import type { OrderStatus } from '@/shared/api/generated/api.schemas'
import { isTemporary } from '@/shared/api/queryRules'
import { config } from '@/shared/config'
import { isFinal } from './orderStatus'

interface ReadState<TData> {
  data: TData | undefined
  error: Error | null
}

/**
 * The options of a query whose orders can still change: by a payment, or by the job of the API that cancels an unpaid order. It
 * asks again until every order is final. TanStack Query does not ask while the page is hidden, and asks at once when the user
 * comes back. When the user leaves the screen it stops, and cancels the request that is on its way.
 */
export function liveOrders<TData>(ordersOf: (data: TData) => { status?: OrderStatus }[]) {
  return {
    // An older answer is shown while a new one is on its way, but it never replaces the question.
    staleTime: 0,
    refetchInterval: ({ state: { data, error } }: { state: ReadState<TData> }) => {
      const canChange = data !== undefined && ordersOf(data).some(({ status }) => !isFinal(status))
      return canChange && (!error || isTemporary(error)) ? config.polling.orderStatusMs : false
    },
  }
}
