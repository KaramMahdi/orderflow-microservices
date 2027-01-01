import type { AddressDto, ProductListItemDto } from '@/shared/api/generated/api.schemas'

export interface DraftLine {
  product: ProductListItemDto
  /** Null while the field is empty. */
  quantity: number | null
}

/** What the user has chosen, before it is an order. */
export interface OrderDraft {
  currency: string
  deliveryAddress: AddressDto
  lines: DraftLine[]
}

/** The price that the user sees. The API converts a missing one (ADR-0044), and decides the real one when the order is placed. */
export function findPrice({ prices }: ProductListItemDto, currency: string) {
  return prices.find((price) => price.currency === currency)?.amount
}
