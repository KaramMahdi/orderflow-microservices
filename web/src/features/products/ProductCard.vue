<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { VCard, VCardItem, VCardSubtitle, VCardText, VCardTitle } from 'vuetify/components/VCard'
import { VChip } from 'vuetify/components/VChip'
import { VHover } from 'vuetify/components/VHover'
import type { ProductListItemDto } from '@/shared/api/generated/api.schemas'
import { useFormats } from '@/shared/i18n/useFormats'
import ProductImage from '@/shared/ui/ProductImage.vue'

const { product, currency } = defineProps<{
  product: ProductListItemDto
  currency: string
}>()

const { t, n } = useI18n()
const { formatMoney } = useFormats()

/** The API converts a missing price (ADR-0044). Nothing is calculated here. */
const price = computed(() => product.prices.find((candidate) => candidate.currency === currency))
</script>

<template>
  <VHover v-slot="{ isHovering, props: hoverProps }">
    <VCard
      v-bind="hoverProps"
      :elevation="isHovering ? 8 : 1"
      rounded="xl"
      height="100%"
      class="d-flex flex-column"
    >
      <div class="position-relative">
        <ProductImage
          :key="product.imageFileId ?? ''"
          :name="product.name"
          :file-id="product.imageFileId"
        />
        <div class="position-absolute top-0 w-100 d-flex justify-end pa-3">
          <VChip
            :color="product.available ? 'green-darken-3' : 'grey-darken-3'"
            variant="flat"
            size="small"
          >
            {{ t('products.available', { count: n(product.available) }) }}
          </VChip>
        </div>
      </div>

      <VCardItem>
        <!-- The kit cuts off what is lower than the line: the tails of Arabic letters. -->
        <VCardTitle tag="h2" class="text-wrap overflow-visible">
          <bdi>{{ product.name }}</bdi>
        </VCardTitle>
        <VCardSubtitle>
          <bdi>{{ product.sku }}</bdi>
        </VCardSubtitle>
      </VCardItem>

      <VCardText class="d-flex flex-column">
        <template v-if="price">
          <bdi class="text-title-large font-weight-bold text-primary">
            {{ formatMoney(price.amount, currency) }}
          </bdi>
          <span v-if="price.isConverted" class="text-body-small text-medium-emphasis">
            {{ t('products.converted') }}
          </span>
        </template>
        <span v-else class="text-medium-emphasis">{{ t('products.noPrice', { currency }) }}</span>
      </VCardText>
    </VCard>
  </VHover>
</template>
