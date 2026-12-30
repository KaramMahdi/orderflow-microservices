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
    >
      <ProductCard :product="product" :currency="currency" />
    </VCol>
  </VRow>
</template>
