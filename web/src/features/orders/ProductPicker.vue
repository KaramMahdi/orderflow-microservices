<script setup lang="ts">
import { keepPreviousData, useQuery } from '@tanstack/vue-query'
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { VAutocomplete } from 'vuetify/components/VAutocomplete'
import { VListItem } from 'vuetify/components/VList'
import { errorText } from '@/shared/api/errorText'
import { searchProducts } from '@/shared/api/generated/api'
import type { ProductListItemDto } from '@/shared/api/generated/api.schemas'
import { config } from '@/shared/config'
import { useFormats } from '@/shared/i18n/useFormats'
import { useLanguage } from '@/shared/i18n/useLanguage'
import { textDirection } from '@/shared/ui/textDirection'
import { findPrice } from './orderDraft'

const { currency } = defineProps<{ currency: string }>()
const emit = defineEmits<{ pick: [product: ProductListItemDto] }>()

const { t, n } = useI18n()
const { language } = useLanguage()
const { formatMoney } = useFormats()

const typed = ref('')
const text = ref('')

watch(typed, (_, __, onCleanup) => {
  const timer = setTimeout(() => {
    text.value = typed.value.trim()
  }, config.search.debounceMs)
  onCleanup(() => clearTimeout(timer))
})

const { data, error, isFetching } = useQuery({
  queryKey: ['product-picker', text, language],
  queryFn: ({ signal }) =>
    searchProducts(
      { Text: text.value, PageNumber: 1, PageSize: config.paging.defaultPageSize },
      { signal },
    ),
  enabled: computed(() => text.value !== ''),
  placeholderData: keepPreviousData,
})

const products = computed(() => (text.value ? (data.value?.items ?? []) : []))
const emptyText = computed(() =>
  t(text.value && !isFetching.value ? 'products.noneFound' : 'orders.pickHint'),
)

function describe(product: ProductListItemDto) {
  const price = findPrice(product, currency)
  return [
    price === undefined ? t('products.noPrice', { currency }) : formatMoney(price, currency),
    t('products.available', { count: n(product.available) }),
  ].join(' · ')
}

function pick(product: ProductListItemDto | null) {
  if (product) {
    emit('pick', product)
  }
}
</script>

<template>
  <!-- The API searches, so the field does not filter again. It never keeps a choice: every one becomes a line of the order. -->
  <VAutocomplete
    v-model:search="typed"
    :model-value="null"
    :items="products"
    item-title="name"
    item-value="id"
    return-object
    no-filter
    :label="t('orders.addProduct')"
    :hint="t('products.searchHint')"
    persistent-hint
    :no-data-text="emptyText"
    :error-messages="error ? errorText(error, t) : []"
    :loading="isFetching"
    :dir="textDirection(typed)"
    prepend-inner-icon="$search"
    menu-icon=""
    variant="outlined"
    @update:model-value="pick"
  >
    <template #item="{ props: itemProps, item }">
      <VListItem v-bind="itemProps" :subtitle="describe(item)">
        <template #title>
          <!-- The kit cuts a long name off, and on an Arabic page it would cut the start of an English one. -->
          <bdi class="text-wrap">{{ item.name }}</bdi>
        </template>
      </VListItem>
    </template>
    <!-- With this slot, the field is empty again after a choice. -->
    <template #selection />
  </VAutocomplete>
</template>
