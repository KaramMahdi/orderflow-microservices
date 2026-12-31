import { followChanges } from '@/shared/api/followChanges'
import type { OrderStatus } from '@/shared/api/generated/api.schemas'
import { isFinal } from './orderStatus'

/** The options of a query with orders: a payment can change them, or the job of the API that cancels an unpaid order. */
export function liveOrders<TData>(ordersOf: (data: TData) => { status?: OrderStatus }[]) {
  return followChanges<TData>((data) => ordersOf(data).some(({ status }) => !isFinal(status)))
}
