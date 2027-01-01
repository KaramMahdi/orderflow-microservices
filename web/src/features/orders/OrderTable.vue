<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { VTable } from 'vuetify/components/VTable'
import type { OrderListItemDto } from '@/shared/api/generated/api.schemas'
import { config } from '@/shared/config'
import { useFormats } from '@/shared/i18n/useFormats'
import OrderStatusLine from './OrderStatusLine.vue'

const { orders } = defineProps<{ orders: OrderListItemDto[] }>()

const { t } = useI18n()
const { formatMoney, formatServerTime } = useFormats()
</script>

<template>
  <VTable class="data-table my-4">
    <thead>
      <tr>
        <th scope="col">{{ t('orders.number') }}</th>
        <th scope="col">{{ t('orders.statusTitle') }}</th>
        <th scope="col">{{ t('orders.total') }}</th>
        <th scope="col">{{ t('orders.date') }}</th>
      </tr>
    </thead>
    <tbody>
      <tr v-for="order in orders" :key="order.orderNumber">
        <td :data-label="t('orders.number')">
          <RouterLink :to="`${config.paths.myOrders}/${order.id}`" class="text-no-wrap">
            <bdi>{{ order.orderNumber }}</bdi>
          </RouterLink>
        </td>
        <td :data-label="t('orders.statusTitle')"><OrderStatusLine :status="order.status" /></td>
        <td class="text-no-wrap" :data-label="t('orders.total')">
          <bdi v-if="order.totalAmount !== undefined">
            {{ formatMoney(order.totalAmount, order.currency) }}
          </bdi>
        </td>
        <td :data-label="t('orders.date')">
          <bdi v-if="order.placedAt">{{ formatServerTime(order.placedAt) }}</bdi>
        </td>
      </tr>
    </tbody>
  </VTable>
</template>
