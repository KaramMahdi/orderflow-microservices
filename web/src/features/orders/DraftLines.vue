<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { VBtn } from 'vuetify/components/VBtn'
import { VCard, VCardText } from 'vuetify/components/VCard'
import { VNumberInput } from 'vuetify/components/VNumberInput'
import { useFormats } from '@/shared/i18n/useFormats'
import { useFieldRules } from '@/shared/ui/fieldRules'
import ProductImage from '@/shared/ui/ProductImage.vue'
import { findPrice, type DraftLine } from './orderDraft'

/** The lines of the draft. The fields write the quantity into them. */
const lines = defineModel<DraftLine[]>({ required: true })
const { currency } = defineProps<{ currency: string }>()

const { t, n } = useI18n()
const { formatMoney } = useFormats()
const { required } = useFieldRules()

function describePrice({ product }: DraftLine) {
  const price = findPrice(product, currency)
  return price === undefined ? t('products.noPrice', { currency }) : formatMoney(price, currency)
}

function remove(removed: DraftLine) {
  lines.value = lines.value.filter((line) => line !== removed)
}
</script>

<template>
  <!-- Every field has the same label, so the name of the product is a part of it for a screen reader. -->
  <div v-if="lines.length > 0" role="list">
    <VCard
      v-for="line in lines"
      :key="line.product.sku"
      role="listitem"
      variant="flat"
      color="surface-light"
      rounded="xl"
      class="mb-3"
    >
      <VCardText class="d-flex flex-wrap align-center ga-4">
        <!-- The name stands next to it, so a screen reader needs no second one. -->
        <div class="thumbnail" aria-hidden="true">
          <ProductImage :name="line.product.name" :file-id="line.product.imageFileId" />
        </div>
        <div class="flex-grow-1">
          <h3 :id="`product-${line.product.id}`" class="text-title-medium">
            <bdi>{{ line.product.name }}</bdi>
          </h3>
          <p>
            <bdi>{{ describePrice(line) }}</bdi>
          </p>
          <p class="text-medium-emphasis">
            {{ t('products.available', { count: n(line.product.available) }) }}
          </p>
        </div>
        <VNumberInput
          :id="`quantity-${line.product.id}`"
          v-model="line.quantity"
          :label="t('orders.quantity')"
          :aria-labelledby="`quantity-${line.product.id}-label product-${line.product.id}`"
          :min="1"
          :rules="[required]"
          control-variant="split"
          hide-details="auto"
          max-width="180"
        />
        <VBtn
          icon="$close"
          variant="text"
          :aria-label="t('orders.remove', { name: line.product.name })"
          @click="remove(line)"
        />
      </VCardText>
    </VCard>
  </div>
</template>

<style scoped>
.thumbnail {
  width: 88px;
  overflow: hidden;
  background: rgb(var(--v-theme-surface));
  border-radius: 12px;
}
</style>
