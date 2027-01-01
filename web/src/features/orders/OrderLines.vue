<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { VTable } from 'vuetify/components/VTable'
import type { OrderDto } from '@/shared/api/generated/api.schemas'
import { useFormats } from '@/shared/i18n/useFormats'

const { order, pricesBefore = undefined } = defineProps<{
  order: OrderDto
  /** The prices that the user saw before the order, by product. Another one is named next to the real one. */
  pricesBefore?: ReadonlyMap<string, number | undefined>
}>()

const { t, n } = useI18n()
const { formatMoney } = useFormats()

/** Every amount is the one of the API. Nothing is calculated here, and what is missing stays empty: a 0.00 would be a lie. */
function describeAmount(amount: number | undefined) {
  return amount === undefined ? '' : formatMoney(amount, order.currency)
}

const lines = computed(() =>
  order.items.map(({ productId = '', productName, quantity, unitPriceAmount, lineTotalAmount }) => {
    const priceBefore = pricesBefore?.get(productId)
    return {
      productId,
      name: productName ?? productId,
      quantity: quantity === undefined ? '' : n(quantity),
      unitPrice: describeAmount(unitPriceAmount),
      priceBefore:
        unitPriceAmount === undefined || priceBefore === unitPriceAmount
          ? ''
          : describeAmount(priceBefore),
      total: describeAmount(lineTotalAmount),
    }
  }),
)
</script>

<template>
  <VTable class="data-table my-4">
    <thead>
      <tr>
        <th scope="col">{{ t('orders.product') }}</th>
        <th scope="col">{{ t('orders.quantity') }}</th>
        <th scope="col">{{ t('orders.unitPrice') }}</th>
        <th scope="col">{{ t('orders.lineTotal') }}</th>
      </tr>
    </thead>
    <tbody>
      <tr v-for="line in lines" :key="line.productId">
        <td class="py-2" :data-label="t('orders.product')">
          <bdi>{{ line.name }}</bdi>
        </td>
        <td :data-label="t('orders.quantity')">{{ line.quantity }}</td>
        <td :data-label="t('orders.unitPrice')">
          <div>
            <bdi>{{ line.unitPrice }}</bdi>
            <p v-if="line.priceBefore" class="text-medium-emphasis">
              {{ t('orders.priceBefore') }} <bdi>{{ line.priceBefore }}</bdi>
            </p>
          </div>
        </td>
        <td :data-label="t('orders.lineTotal')">
          <bdi>{{ line.total }}</bdi>
        </td>
      </tr>
    </tbody>
  </VTable>
  <p class="receipt text-headline-small my-4">
    {{ t('orders.totalLabel') }}
    <bdi class="font-weight-bold">{{ describeAmount(order.totalAmount) }}</bdi>
  </p>
</template>
