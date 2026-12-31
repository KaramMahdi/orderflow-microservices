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
  <VTable class="my-4">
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
        <td class="py-2">
          <bdi>{{ line.name }}</bdi>
        </td>
        <td>{{ line.quantity }}</td>
        <td>
          <bdi>{{ line.unitPrice }}</bdi>
          <p v-if="line.priceBefore" class="text-medium-emphasis">
            {{ t('orders.priceBefore') }} <bdi>{{ line.priceBefore }}</bdi>
          </p>
        </td>
        <td>
          <bdi>{{ line.total }}</bdi>
        </td>
      </tr>
    </tbody>
  </VTable>
  <!-- Not in the table: on a narrow screen the table is wider than the screen, and the total would be out of sight. -->
  <p class="text-title-medium my-4">
    {{ t('orders.totalLabel') }} <bdi>{{ describeAmount(order.totalAmount) }}</bdi>
  </p>
</template>
