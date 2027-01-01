<script setup lang="ts">
import { computed, onMounted, useTemplateRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { VAlert } from 'vuetify/components/VAlert'
import { VBtn } from 'vuetify/components/VBtn'
import { errorText } from '@/shared/api/errorText'
import type { OrderDto } from '@/shared/api/generated/api.schemas'
import OrderSummary from './OrderSummary.vue'
import PostageStamp from './PostageStamp.vue'
import { useMyOrder } from './useMyOrder'

const { placed, pricesBefore } = defineProps<{
  /** The answer to the new order. */
  placed: OrderDto & { id: string }
  /** What the user saw when they sent it, by product. */
  pricesBefore: ReadonlyMap<string, number | undefined>
}>()

const emit = defineEmits<{ orderAgain: [] }>()

const { t } = useI18n()
const heading = useTemplateRef('heading')

const { order: found, error, isRefreshing, refresh } = useMyOrder(() => placed.id, placed)
/** The answer to the order counts until the API has sent a newer one. */
const order = computed(() => found.value ?? placed)

const hasOtherPrices = computed(() =>
  order.value.items.some(({ productId = '', unitPriceAmount }) => {
    const before = pricesBefore.get(productId)
    return before !== undefined && unitPriceAmount !== undefined && before !== unitPriceAmount
  }),
)

// The form with its button is gone. The focus goes to what has taken its place.
onMounted(() => heading.value?.focus())
</script>

<template>
  <div class="banner bg-hero mb-4">
    <h2 ref="heading" tabindex="-1" class="text-headline-small">
      {{ t('orders.placed') }} <bdi class="text-no-wrap">{{ order.orderNumber }}</bdi>
    </h2>
    <PostageStamp class="stamp" />
  </div>

  <!-- Karam, 2026-12-30 (ADR-0044): the user learns of another price after the order, and only then. -->
  <VAlert v-if="hasOtherPrices" type="warning" class="my-4">{{ t('orders.priceChanged') }}</VAlert>
  <VAlert v-if="error" type="error" class="my-4">{{ errorText(error, t) }}</VAlert>

  <OrderSummary
    :order="order"
    :is-refreshing="isRefreshing"
    :prices-before="pricesBefore"
    @refresh="refresh"
  />

  <VBtn variant="outlined" class="mt-6" @click="emit('orderAgain')">
    {{ t('navigation.createOrder') }}
  </VBtn>
</template>

<style scoped>
.banner {
  display: flex;
  gap: 16px;
  align-items: center;
  justify-content: space-between;
  padding: 16px clamp(20px, 3vw, 36px);
  border-radius: 24px;
}

.stamp {
  flex-shrink: 0;
  width: clamp(84px, 14vw, 120px);
}
</style>
