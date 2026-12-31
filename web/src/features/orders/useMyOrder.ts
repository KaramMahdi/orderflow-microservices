import { useQuery } from '@tanstack/vue-query'
import { toValue, type MaybeRefOrGetter } from 'vue'
import { getMyOrder } from '@/shared/api/generated/api'
import type { OrderDto } from '@/shared/api/generated/api.schemas'
import { useLanguage } from '@/shared/i18n/useLanguage'
import { useRefresh } from '@/shared/ui/useRefresh'
import { liveOrders } from './liveOrders'

export const MY_ORDER_KEY = 'my-order'

/** One order of the customer, with the status that it has now. The answer to a new order is shown until the first read. */
export function useMyOrder(id: MaybeRefOrGetter<string>, placed?: OrderDto) {
  const { language } = useLanguage()

  const {
    data: order,
    error,
    refetch,
  } = useQuery({
    queryKey: [MY_ORDER_KEY, id, language],
    queryFn: ({ signal }) => getMyOrder(toValue(id), { signal }),
    placeholderData: (before: OrderDto | undefined) => before ?? placed,
    ...liveOrders((found: OrderDto) => [found]),
  })

  return { order, error, ...useRefresh(refetch) }
}
