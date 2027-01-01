<script setup lang="ts">
import { keepPreviousData, useQuery, useQueryClient } from '@tanstack/vue-query'
import { computed, nextTick, useTemplateRef, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { VAlert } from 'vuetify/components/VAlert'
import { VBtn } from 'vuetify/components/VBtn'
import { errorText } from '@/shared/api/errorText'
import { getMyPayments, retryPayment, startPayment } from '@/shared/api/generated/api'
import {
  OrderStatus,
  PaymentStatus,
  type OrderDto,
  type PagedResultDtoOfPaymentDto,
  type PaymentDto,
} from '@/shared/api/generated/api.schemas'
import { useChange } from '@/shared/api/useChange'
import { useFormats } from '@/shared/i18n/useFormats'
import { useLanguage } from '@/shared/i18n/useLanguage'
import ChangeError from '@/shared/ui/ChangeError.vue'
import { paymentKey } from './paymentStatus'
import { MY_ORDER_KEY } from './useMyOrder'

const PAYMENTS_KEY = 'my-payments'

const { order } = defineProps<{ order: OrderDto & { id: string } }>()

const { t } = useI18n()
const { language } = useLanguage()
const { formatMoney } = useFormats()
const queryClient = useQueryClient()

const {
  data: payments,
  error: readingError,
  refetch,
} = useQuery({
  // With the status of the order: when it changes, something has happened to the payment too.
  queryKey: [PAYMENTS_KEY, () => order.id, () => order.status, language],
  queryFn: ({ signal }) => getMyPayments({ OrderId: order.id }, { signal }),
  placeholderData: keepPreviousData,
  staleTime: 0,
})
/** An order has one payment, with as many attempts as it needs (ADR-0001). */
const payment = computed(() => payments.value?.items[0])

/** Only a confirmed order waits for its payment. The API decides again. */
const canPay = computed(
  () =>
    order.status === OrderStatus.Confirmed &&
    payments.value !== undefined &&
    payment.value?.status !== PaymentStatus.Completed,
)
const amount = computed(() =>
  order.totalAmount === undefined ? '' : formatMoney(order.totalAmount, order.currency),
)
const outcomeKey = computed(() => paymentKey(payment.value?.status, order.status))

function readOrder() {
  void queryClient.invalidateQueries({ queryKey: [MY_ORDER_KEY, order.id] })
}

const paying = useChange({
  name: 'pay-order',
  send: (orderId: string) =>
    payment.value?.id ? retryPayment(payment.value.id) : startPayment({ orderId }),
  // The answer is the payment as it is now: the button must not wait for another read.
  onSuccess: (result: PaymentDto) => {
    const page: PagedResultDtoOfPaymentDto = { items: [result], totalCount: 1 }
    queryClient.setQueriesData({ queryKey: [PAYMENTS_KEY, order.id] }, page)
    readOrder()
  },
  // Without an answer of the provider the payment exists, and the next click must try that one again.
  onFailure: () => {
    void queryClient.invalidateQueries({ queryKey: [PAYMENTS_KEY, order.id] })
    readOrder()
  },
})
const { error: payingError, isPending, secondsLeft } = paying

const button = useTemplateRef('button')
const outcome = useTemplateRef('outcome')

// When the order is paid or cancelled, the button goes away. Its focus moves to what became of the payment.
watch(canPay, async (can) => {
  if (!can && button.value?.$el === document.activeElement) {
    await nextTick()
    outcome.value?.focus()
  }
})
</script>

<template>
  <VAlert v-if="readingError" type="error" class="my-4">
    {{ errorText(readingError, t) }}
    <template #append>
      <VBtn variant="outlined" @click="refetch()">{{ t('actions.tryAgain') }}</VBtn>
    </template>
  </VAlert>

  <div ref="outcome" role="status" tabindex="-1">
    <p v-if="outcomeKey && !payingError" class="my-4">{{ t(outcomeKey) }}</p>
  </div>
  <ChangeError v-if="payingError" :error="payingError" :seconds-left="secondsLeft" />
  <VBtn
    v-if="canPay"
    ref="button"
    color="primary"
    size="large"
    :loading="isPending"
    :disabled="secondsLeft > 0"
    @click="paying.run(order.id)"
  >
    {{ t(payment ? 'payments.tryAgain' : 'payments.pay', { amount }) }}
  </VBtn>
</template>
