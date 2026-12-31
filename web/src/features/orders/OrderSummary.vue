<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { VBtn } from 'vuetify/components/VBtn'
import type { OrderDto } from '@/shared/api/generated/api.schemas'
import { useFormats } from '@/shared/i18n/useFormats'
import OrderLines from './OrderLines.vue'
import OrderPayment from './OrderPayment.vue'
import OrderStatusLine from './OrderStatusLine.vue'

/** An order as the API sent it last, for the page of a new order and for the page of its details. */
const { order, pricesBefore = undefined } = defineProps<{
  order: OrderDto
  isRefreshing: boolean
  pricesBefore?: ReadonlyMap<string, number | undefined>
}>()

const emit = defineEmits<{ refresh: [] }>()

const { t } = useI18n()
const { formatServerTime } = useFormats()

const addressParts = computed(() => {
  const { street, city, postalCode, countryCode } = order.deliveryAddress
  return [street, city, postalCode, countryCode].flatMap((part) => (part ? [part] : []))
})
</script>

<template>
  <div class="d-flex flex-wrap align-center ga-4 my-4">
    <p role="status">{{ t('orders.statusLabel') }} <OrderStatusLine :status="order.status" /></p>
    <VBtn variant="outlined" :loading="isRefreshing" @click="emit('refresh')">
      {{ t('orders.readStatus') }}
    </VBtn>
  </div>
  <p v-if="order.placedAt">
    {{ t('orders.placedAt') }} <bdi>{{ formatServerTime(order.placedAt) }}</bdi>
    {{ t('orders.serverTime') }}
  </p>

  <OrderLines :order="order" v-bind="pricesBefore && { pricesBefore }" />
  <OrderPayment v-if="order.id" :key="order.id" :order="{ ...order, id: order.id }" />

  <h2 class="text-title-large mt-6 mb-2">{{ t('orders.deliveryAddress') }}</h2>
  <p v-for="(part, index) in addressParts" :key="index">
    <bdi>{{ part }}</bdi>
  </p>
</template>
