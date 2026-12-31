<script setup lang="ts">
import { reactive, useTemplateRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { VBtn } from 'vuetify/components/VBtn'
import { VForm } from 'vuetify/components/VForm'
import { VSelect } from 'vuetify/components/VSelect'
import type { AddressDto, ProductListItemDto } from '@/shared/api/generated/api.schemas'
import AddressFields from '@/shared/ui/AddressFields.vue'
import { isFormValid } from '@/shared/ui/submitForm'
import DraftLines from './DraftLines.vue'
import type { OrderDraft } from './orderDraft'
import ProductPicker from './ProductPicker.vue'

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

const { t } = useI18n()
const form = useTemplateRef('form')

const draft = reactive<OrderDraft>({
  currency: defaultCurrency,
  deliveryAddress: { ...address },
  lines: [],
})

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
    <VSelect
      v-model="draft.currency"
      :items="currencies"
      :label="t('products.currency')"
      :hint="t('orders.currencyHint')"
      persistent-hint
      variant="outlined"
      class="mb-4"
    />

    <h2 class="text-title-large my-4">{{ t('navigation.products') }}</h2>
    <ProductPicker :currency="draft.currency" class="mb-4" @pick="add" />
    <DraftLines v-model="draft.lines" :currency="draft.currency" />
    <p v-if="draft.lines.length === 0" class="text-medium-emphasis">{{ t('orders.noLines') }}</p>

    <h2 class="text-title-large my-4">{{ t('orders.deliveryAddress') }}</h2>
    <AddressFields v-model="draft.deliveryAddress" />

    <p class="my-4">{{ t('orders.totalHint') }}</p>
    <slot />
    <VBtn
      color="primary"
      size="large"
      :loading="isSending"
      :disabled="isBlocked || draft.lines.length === 0"
      @click="place"
    >
      {{ t('orders.place') }}
    </VBtn>
  </VForm>
</template>
