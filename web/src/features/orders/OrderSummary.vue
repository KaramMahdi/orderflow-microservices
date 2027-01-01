<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { VBtn } from 'vuetify/components/VBtn'
import { VCard } from 'vuetify/components/VCard'
import type { OrderDto } from '@/shared/api/generated/api.schemas'
import { useFormats } from '@/shared/i18n/useFormats'
import OrderJourney from './OrderJourney.vue'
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
  <VCard class="panel pa-5 pa-sm-6 my-4">
    <OrderJourney :status="order.status" class="mb-6" />
    <div class="d-flex flex-wrap align-center ga-4">
      <p role="status">{{ t('orders.statusLabel') }} <OrderStatusLine :status="order.status" /></p>
      <VBtn variant="tonal" color="primary" :loading="isRefreshing" @click="emit('refresh')">
        {{ t('orders.readStatus') }}
      </VBtn>
    </div>
    <p v-if="order.placedAt" class="mt-4">
      {{ t('orders.placedAt') }} <bdi>{{ formatServerTime(order.placedAt) }}</bdi>
      {{ t('orders.serverTime') }}
    </p>
  </VCard>

  <OrderLines :order="order" v-bind="pricesBefore && { pricesBefore }" />
  <OrderPayment v-if="order.id" :key="order.id" :order="{ ...order, id: order.id }" />

  <VCard class="panel airmail pa-6 mt-6">
    <h2 class="text-title-large mb-2">{{ t('orders.deliveryAddress') }}</h2>
    <p v-for="(part, index) in addressParts" :key="index">
      <bdi>{{ part }}</bdi>
    </p>
  </VCard>
</template>
