<script setup lang="ts">
import { useQueryClient } from '@tanstack/vue-query'
import { computed, useTemplateRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { VAlert } from 'vuetify/components/VAlert'
import { VBtn } from 'vuetify/components/VBtn'
import { VEmptyState } from 'vuetify/components/VEmptyState'
import { VProgressLinear } from 'vuetify/components/VProgressLinear'
import { ApiError } from '@/shared/api/ApiError'
import { errorText } from '@/shared/api/errorText'
import { createOrder } from '@/shared/api/generated/api'
import { PRODUCTS_KEY } from '@/shared/api/queryRules'
import { useChange } from '@/shared/api/useChange'
import { useCurrencies } from '@/shared/api/useCurrencies'
import { useMyCustomer } from '@/shared/api/useMyCustomer'
import { config } from '@/shared/config'
import ChangeError from '@/shared/ui/ChangeError.vue'
import ParcelArt from '@/shared/ui/ParcelArt.vue'
import { findPrice, type OrderDraft } from './orderDraft'
import OrderForm from './OrderForm.vue'
import PlacedOrder from './PlacedOrder.vue'

const { t } = useI18n()
const queryClient = useQueryClient()
const { customer, error: customerError, refetch: readCustomer } = useMyCustomer()
const { data: currencies, error: currenciesError, refetch: readCurrencies } = useCurrencies()

const readingError = computed(() => customerError.value ?? currenciesError.value)

async function send({ currency, deliveryAddress, lines }: OrderDraft) {
  // Read before the answer: the form can show other prices by then.
  const pricesBefore = new Map(
    lines.map(({ product }) => [product.id ?? '', findPrice(product, currency)]),
  )
  const { id = '', ...order } = await createOrder({
    currency,
    deliveryAddress,
    items: lines.map(({ product, quantity }) => ({
      ...(product.id && { productId: product.id }),
      quantity: quantity ?? 0,
    })),
  })
  return { placed: { id, ...order }, pricesBefore }
}

const {
  run: place,
  reset,
  data: result,
  error,
  isPending,
  secondsLeft,
} = useChange({
  name: 'create-order',
  send,
  // The order has reserved some of the stock.
  onSuccess: () => void queryClient.invalidateQueries({ queryKey: [PRODUCTS_KEY] }),
})

/** Without an answer, nobody knows whether the API has placed the order. Sending it again could make a second one. */
const isUnanswered = computed(
  () => error.value instanceof ApiError && error.value.code === undefined,
)

const heading = useTemplateRef('heading')

/** The button of the placed order goes away with it, so the focus moves to the top of the empty form. */
function orderAgain() {
  reset()
  heading.value?.focus()
}

function tryAgain() {
  if (customerError.value) {
    readCustomer()
  }
  if (currenciesError.value) {
    readCurrencies()
  }
}
</script>

<template>
  <h1 ref="heading" tabindex="-1" class="mb-4">{{ t('navigation.createOrder') }}</h1>

  <PlacedOrder v-if="result" v-bind="result" @order-again="orderAgain" />
  <template v-else>
    <VAlert v-if="readingError" type="error" class="my-4">
      {{ errorText(readingError, t) }}
      <template #append>
        <VBtn variant="outlined" @click="tryAgain">{{ t('actions.tryAgain') }}</VBtn>
      </template>
    </VAlert>

    <VEmptyState
      v-if="customer === null"
      :title="t('orders.detailsMissing')"
      :text="t('orders.detailsMissingHint')"
    >
      <template #media><ParcelArt class="empty-art" /></template>
      <template #actions>
        <VBtn color="primary" :to="config.paths.myDetails">{{ t('navigation.myDetails') }}</VBtn>
      </template>
    </VEmptyState>
    <template v-else-if="customer && currencies">
      <OrderForm
        :address="customer.address"
        :currencies="currencies.supported"
        :default-currency="currencies.default"
        :is-sending="isPending"
        :is-blocked="secondsLeft > 0"
        @place="place"
      >
        <ChangeError v-if="error" :error="error" :seconds-left="secondsLeft">
          <p v-if="isUnanswered" class="mt-2">
            {{ t('orders.unanswered') }}
            <RouterLink :to="config.paths.myOrders">
              {{ t('navigation.myOrders') }}
            </RouterLink>
          </p>
        </ChangeError>
      </OrderForm>
    </template>
    <VProgressLinear v-else-if="!readingError" indeterminate :aria-label="t('actions.loading')" />
  </template>
</template>
