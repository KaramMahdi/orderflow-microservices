<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { VAlert } from 'vuetify/components/VAlert'
import { VBtn } from 'vuetify/components/VBtn'
import { VProgressLinear } from 'vuetify/components/VProgressLinear'
import { errorText } from '@/shared/api/errorText'
import { config } from '@/shared/config'
import OrderSummary from './OrderSummary.vue'
import { useMyOrder } from './useMyOrder'

const { id } = defineProps<{ id: string }>()

const { t } = useI18n()
const { order, error, isRefreshing, refresh } = useMyOrder(() => id)
</script>

<template>
  <h1 class="mb-4">
    {{ t('orders.details') }} <bdi v-if="order" class="text-no-wrap">{{ order.orderNumber }}</bdi>
  </h1>

  <VAlert v-if="error" type="error" class="my-4">
    {{ errorText(error, t) }}
    <template v-if="!order" #append>
      <VBtn variant="outlined" :loading="isRefreshing" @click="refresh">
        {{ t('actions.tryAgain') }}
      </VBtn>
    </template>
  </VAlert>
  <OrderSummary v-if="order" :order="order" :is-refreshing="isRefreshing" @refresh="refresh" />
  <VProgressLinear v-else-if="!error" indeterminate :aria-label="t('actions.loading')" />

  <VBtn variant="outlined" class="mt-6" :to="config.paths.myOrders">
    {{ t('navigation.myOrders') }}
  </VBtn>
</template>
