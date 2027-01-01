<script setup lang="ts">
import { reactive, useTemplateRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { VBtn } from 'vuetify/components/VBtn'
import { VCard } from 'vuetify/components/VCard'
import { VForm } from 'vuetify/components/VForm'
import { VCol, VRow } from 'vuetify/components/VGrid'
import { VSelect } from 'vuetify/components/VSelect'
import type { AddressDto, ProductListItemDto } from '@/shared/api/generated/api.schemas'
import { useFormats } from '@/shared/i18n/useFormats'
import AddressFields from '@/shared/ui/AddressFields.vue'
import ProductPicker from '@/shared/ui/ProductPicker.vue'
import { isFormValid } from '@/shared/ui/submitForm'
import DraftLines from './DraftLines.vue'
import { findPrice, type OrderDraft } from './orderDraft'

const { address, currencies, defaultCurrency, isSending, isBlocked } = defineProps<{
  /** The one of the customer. The user can send this order somewhere else. */
  address: AddressDto
  currencies: string[]
  defaultCurrency: string
  isSending: boolean
  isBlocked: boolean
}>()

const emit = defineEmits<{ place: [draft: OrderDraft] }>()

/** What came of the last try. It stands before the button, or it would be below the end of a small screen. */
defineSlots<{ default?: () => unknown }>()

const { t, n } = useI18n()
const { formatMoney } = useFormats()
const form = useTemplateRef('form')

const draft = reactive<OrderDraft>({
  currency: defaultCurrency,
  deliveryAddress: { ...address },
  lines: [],
})

function describe(product: ProductListItemDto) {
  const { currency } = draft
  const price = findPrice(product, currency)
  return [
    price === undefined ? t('products.noPrice', { currency }) : formatMoney(price, currency),
    t('products.available', { count: n(product.available) }),
  ].join(' · ')
}

/** The API takes each product once, so a second choice of the same one is one more of it. */
function add(product: ProductListItemDto) {
  const line = draft.lines.find((candidate) => candidate.product.id === product.id)
  if (line) {
    line.quantity = (line.quantity ?? 0) + 1
  } else {
    draft.lines.push({ product, quantity: 1 })
  }
}

async function place() {
  if (form.value && (await isFormValid(form.value.validate()))) {
    emit('place', draft)
  }
}
</script>

<template>
  <!-- No button of the type "submit": the Enter key in a field must not buy anything. -->
  <VForm ref="form" :disabled="isSending" @submit.prevent>
    <VRow>
      <VCol cols="12" lg="7">
        <VCard class="panel pa-4 pa-sm-6 h-100">
          <VSelect
            v-model="draft.currency"
            :items="currencies"
            :label="t('products.currency')"
            :hint="t('orders.currencyHint')"
            persistent-hint
            class="mb-4"
          />

          <h2 class="text-title-large my-4">{{ t('navigation.products') }}</h2>
          <ProductPicker
            :label="t('orders.addProduct')"
            :describe="describe"
            class="mb-4"
            @pick="add"
          />
          <DraftLines v-model="draft.lines" :currency="draft.currency" />
          <p v-if="draft.lines.length === 0" class="text-medium-emphasis">
            {{ t('orders.noLines') }}
          </p>
        </VCard>
      </VCol>
      <VCol cols="12" lg="5">
        <VCard class="panel airmail pa-6">
          <h2 class="text-title-large mb-4">{{ t('orders.deliveryAddress') }}</h2>
          <AddressFields v-model="draft.deliveryAddress" />

          <p class="my-4">{{ t('orders.totalHint') }}</p>
          <slot />
          <VBtn
            color="primary"
            size="large"
            block
            :loading="isSending"
            :disabled="isBlocked || draft.lines.length === 0"
            @click="place"
          >
            {{ t('orders.place') }}
          </VBtn>
        </VCard>
      </VCol>
    </VRow>
  </VForm>
</template>
