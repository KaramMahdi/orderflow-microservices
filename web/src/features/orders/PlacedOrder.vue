<script setup lang="ts">
import { useQuery } from '@tanstack/vue-query'
import { computed, onMounted, useTemplateRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { VAlert } from 'vuetify/components/VAlert'
import { VBtn } from 'vuetify/components/VBtn'
import { VChip } from 'vuetify/components/VChip'
import { VTable } from 'vuetify/components/VTable'
import { errorText } from '@/shared/api/errorText'
import { getMyOrder } from '@/shared/api/generated/api'
import type { OrderDto } from '@/shared/api/generated/api.schemas'
import { useFormats } from '@/shared/i18n/useFormats'
import { useLanguage } from '@/shared/i18n/useLanguage'
import { statusKey } from './orderStatus'

const { placed, products } = defineProps<{
  /** The answer to the new order. */
  placed: OrderDto & { id: string }
  /** What the user saw when they sent it: the order itself knows only the ids of its products. */
  products: ReadonlyMap<string, { name: string; price: number | undefined }>
}>()

const emit = defineEmits<{ orderAgain: [] }>()

const { t, n } = useI18n()
const { language } = useLanguage()
const { formatMoney, formatServerTime } = useFormats()
const heading = useTemplateRef('heading')

// The status can change at any time: a payment, or the job that cancels an unpaid order. So it is always read from the API.
const { data, error, isFetching, refetch } = useQuery({
  queryKey: ['my-order', placed.id, language],
  queryFn: ({ signal }) => getMyOrder(placed.id, { signal }),
})
/** The newest one that the API sent. The answer to the order counts until then. */
const order = computed<OrderDto>((before) => data.value ?? before ?? placed)

/** Every amount is the one of the API. Nothing is calculated here, and what is missing stays empty: a 0.00 would be a lie. */
function describeAmount(amount: number | undefined) {
  return amount === undefined ? '' : formatMoney(amount, order.value.currency)
}

const lines = computed(() =>
  order.value.items.map(({ productId = '', quantity, unitPriceAmount, lineTotalAmount }) => {
    const { name = productId, price = unitPriceAmount } = products.get(productId) ?? {}
    return {
      productId,
      name,
      quantity: quantity === undefined ? '' : n(quantity),
      unitPrice: describeAmount(unitPriceAmount),
      priceBefore:
        unitPriceAmount === undefined || price === unitPriceAmount ? '' : describeAmount(price),
      total: describeAmount(lineTotalAmount),
    }
  }),
)
const hasOtherPrices = computed(() => lines.value.some((line) => line.priceBefore))

// The form with its button is gone. The focus goes to what has taken its place.
onMounted(() => heading.value?.focus())
</script>

<template>
  <h2 ref="heading" tabindex="-1" class="text-title-large mb-4">
    {{ t('orders.placed') }} <bdi>{{ order.orderNumber }}</bdi>
  </h2>

  <!-- Karam, 2026-12-30 (ADR-0044): the user learns of another price after the order, and only then. -->
  <VAlert v-if="hasOtherPrices" type="warning" class="my-4">{{ t('orders.priceChanged') }}</VAlert>

  <div class="d-flex flex-wrap align-center ga-4 my-4">
    <p role="status">
      {{ t('orders.statusLabel') }} <VChip>{{ t(statusKey(order.status)) }}</VChip>
    </p>
    <VBtn variant="outlined" :loading="isFetching" @click="refetch()">
      {{ t('orders.readStatus') }}
    </VBtn>
  </div>
  <VAlert v-if="error" type="error" class="my-4">{{ errorText(error, t) }}</VAlert>

  <p v-if="order.placedAt">
    {{ t('orders.placedAt') }} <bdi>{{ formatServerTime(order.placedAt) }}</bdi>
  </p>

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
        <td>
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
    <tfoot>
      <tr>
        <th scope="row" colspan="3">{{ t('orders.total') }}</th>
        <td>
          <bdi class="font-weight-bold">
            {{ describeAmount(order.totalAmount) }}
          </bdi>
        </td>
      </tr>
    </tfoot>
  </VTable>

  <VBtn color="primary" @click="emit('orderAgain')">{{ t('navigation.createOrder') }}</VBtn>
</template>
