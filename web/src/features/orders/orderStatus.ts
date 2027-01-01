import { OrderStatus } from '@/shared/api/generated/api.schemas'

/** The type makes the build fail when the API gets a status that is missing here. */
const STATUS_KEYS: Record<OrderStatus, string> = {
  [OrderStatus.Placed]: 'orders.status.placed',
  [OrderStatus.Confirmed]: 'orders.status.confirmed',
  [OrderStatus.Paid]: 'orders.status.paid',
  [OrderStatus.Cancelled]: 'orders.status.cancelled',
}

/** ADR-0001: nothing changes a paid or a cancelled order any more. */
const FINAL_STATUSES: readonly (OrderStatus | undefined)[] = [
  OrderStatus.Paid,
  OrderStatus.Cancelled,
]

/** A status that this page does not know is not final: the next one can be. */
export function isFinal(status: OrderStatus | undefined) {
  return FINAL_STATUSES.includes(status)
}

/** Only a help for the eye: the text says it too. */
const STATUS_COLORS: Partial<Record<OrderStatus, string>> = {
  [OrderStatus.Confirmed]: 'warning',
  [OrderStatus.Paid]: 'success',
}

export function statusColor(status: OrderStatus | undefined) {
  return status && STATUS_COLORS[status]
}

/** The API can be newer than the page that is open: it then sends a status that this page does not know. */
export function statusKey(status: OrderStatus | undefined) {
  return (status && STATUS_KEYS[status]) ?? 'orders.status.unknown'
}
