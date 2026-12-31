import { OrderStatus, PaymentStatus } from '@/shared/api/generated/api.schemas'

/** The type makes the build fail when the API gets a status that is missing here. */
const PAYMENT_KEYS: Record<PaymentStatus, string> = {
  [PaymentStatus.Pending]: 'payments.unanswered',
  [PaymentStatus.Completed]: 'payments.received',
  [PaymentStatus.Failed]: 'payments.declined',
  [PaymentStatus.Refunded]: 'payments.refunded',
}

/** What the user reads about the payment of an order, if there is something to say. */
export function paymentKey(payment: PaymentStatus | undefined, order: OrderStatus | undefined) {
  if (order === OrderStatus.Cancelled) {
    // Money that was collected too late goes back (ADR-0001). Nobody tries again here, so the other texts would be wrong.
    return payment === PaymentStatus.Completed
      ? 'payments.refundComing'
      : payment === PaymentStatus.Refunded
        ? PAYMENT_KEYS[payment]
        : undefined
  }
  return payment && PAYMENT_KEYS[payment]
}
