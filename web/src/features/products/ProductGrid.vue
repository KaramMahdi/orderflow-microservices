<script setup lang="ts">
import { VCol, VRow } from 'vuetify/components/VGrid'
import type { ProductListItemDto } from '@/shared/api/generated/api.schemas'
import ProductCard from './ProductCard.vue'

const { products, currency } = defineProps<{
  products: ProductListItemDto[]
  currency: string
}>()
</script>

<template>
  <VRow role="list">
    <VCol
      v-for="product in products"
      :key="product.sku"
      role="listitem"
      cols="12"
      sm="6"
      md="4"
      lg="3"
      class="place"
    >
      <ProductCard :product="product" :currency="currency" />
    </VCol>
  </VRow>
</template>

<style scoped>
.place {
  animation: rise calc(var(--arrival) * 1.4) ease-out backwards;
}

.place:nth-child(4n + 2) {
  animation-delay: calc(var(--arrival) * 0.2);
}

.place:nth-child(4n + 3) {
  animation-delay: calc(var(--arrival) * 0.4);
}

.place:nth-child(4n + 4) {
  animation-delay: calc(var(--arrival) * 0.6);
}

@keyframes rise {
  from {
    opacity: 0;
    transform: translateY(10px);
  }
}
</style>
