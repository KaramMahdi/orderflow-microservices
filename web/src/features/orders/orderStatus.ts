import { OrderStatus } from '@/shared/api/generated/api.schemas'

/** The type makes the build fail when the API gets a status that is missing here. */
const STATUS_KEYS: Record<OrderStatus, string> = {
  [OrderStatus.Placed]: 'orders.status.placed',
  [OrderStatus.Confirmed]: 'orders.status.confirmed',
  [OrderStatus.Paid]: 'orders.status.paid',
  [OrderStatus.Cancelled]: 'orders.status.cancelled',
}

/** The API can be newer than the page that is open: it then sends a status that this page does not know. */
export function statusKey(status: OrderStatus | undefined) {
  return (status && STATUS_KEYS[status]) ?? 'orders.status.unknown'
}
