<script setup lang="ts">
import { keepPreviousData, useQuery } from '@tanstack/vue-query'
import { computed, watch } from 'vue'
import { I18nT, useI18n } from 'vue-i18n'
import { VAlert } from 'vuetify/components/VAlert'
import { VBtn } from 'vuetify/components/VBtn'
import { VEmptyState } from 'vuetify/components/VEmptyState'
import { VPagination } from 'vuetify/components/VPagination'
import { VProgressLinear } from 'vuetify/components/VProgressLinear'
import { errorText } from '@/shared/api/errorText'
import { getCategories, getProducts, searchProducts } from '@/shared/api/generated/api'
import { useCurrencies } from '@/shared/api/useCurrencies'
import { config } from '@/shared/config'
import { useLanguage } from '@/shared/i18n/useLanguage'
import ParcelArt from '@/shared/ui/ParcelArt.vue'
import ProductFilters from './ProductFilters.vue'
import ProductGrid from './ProductGrid.vue'
import ProductGridLoading from './ProductGridLoading.vue'
import ProductsHero from './ProductsHero.vue'
import { useProductsAddress } from './useProductsAddress'

const { defaultPageSize, maxPageSize } = config.paging

const { t, n } = useI18n()
const { language } = useLanguage()
const { address, goTo, replaceWith } = useProductsAddress()

// The language is part of every key, because the message of an error comes from the API in the language of the request.
const categoriesQuery = useQuery({
  queryKey: ['categories', language],
  queryFn: ({ signal }) => getCategories({ PageSize: maxPageSize }, { signal }),
  placeholderData: keepPreviousData,
})
const currenciesQuery = useCurrencies()

const search = computed(() => address.value.search)
const page = computed(() => address.value.page)
const categories = computed(() => categoriesQuery.data.value?.items ?? [])
const currencies = computed(() => currenciesQuery.data.value?.supported ?? [])

const categoryId = computed(
  () =>
    (categories.value.find(({ id }) => id === address.value.category) ?? categories.value[0])?.id,
)
const currency = computed(
  () =>
    currencies.value.find((code) => code === address.value.currency) ??
    currenciesQuery.data.value?.default,
)

const productsQuery = useQuery({
  // The API searches in all categories, so a search does not depend on the chosen one.
  queryKey: computed(() => [
    'products',
    search.value ? { search: search.value } : { categoryId: categoryId.value },
    page.value,
    language.value,
  ]),
  queryFn: async ({ signal }) => {
    const paging = { PageNumber: page.value, PageSize: defaultPageSize }
    const result = search.value
      ? await searchProducts({ Text: search.value, ...paging }, { signal })
      : await getProducts(
          { ...(categoryId.value && { CategoryId: categoryId.value }), ...paging },
          { signal },
        )
    return { ...result, page: paging.PageNumber }
  },
  enabled: computed(() => search.value !== '' || categoryId.value !== undefined),
  placeholderData: keepPreviousData,
})

const queries = [categoriesQuery, currenciesQuery, productsQuery]
const error = computed(() => queries.find((query) => query.error.value)?.error.value)
const products = computed(() => productsQuery.data.value)
const pageCount = computed(() => Math.ceil((products.value?.totalCount ?? 0) / defaultPageSize))
const isEmpty = computed(() =>
  products.value
    ? products.value.totalCount === 0
    : !search.value && categoriesQuery.data.value?.totalCount === 0,
)

function tryAgain() {
  for (const query of queries) {
    if (query.isError.value) {
      query.refetch()
    }
  }
}

// An old link can name a page that is no longer there. For a moment after "back", the rows are still those of another list:
// their page is not the one of the address, so they say nothing about it.
watch([products, page], ([list, current]) => {
  if (list?.page === current && pageCount.value > 0 && current > pageCount.value) {
    replaceWith({ page: pageCount.value })
  }
})
</script>

<template>
  <ProductsHero />

  <ProductFilters
    :search="search"
    :categories="categories"
    :currencies="currencies"
    :category="search ? null : (categoryId ?? null)"
    :currency="currency ?? null"
    @search="replaceWith({ search: $event })"
    @update:category="goTo({ category: $event ?? '', search: '' })"
    @update:currency="replaceWith({ currency: $event ?? '', page })"
  />

  <VAlert v-if="error" type="error" class="my-4">
    {{ errorText(error, t) }}
    <template #append>
      <VBtn variant="outlined" @click="tryAgain">{{ t('actions.tryAgain') }}</VBtn>
    </template>
  </VAlert>

  <VEmptyState v-if="isEmpty" :title="t(search ? 'products.noneFound' : 'products.noneInCategory')">
    <template #media><ParcelArt class="empty-art" /></template>
    <template #text>
      <I18nT v-if="search" keypath="products.noneFoundHint" scope="global">
        <template #search>
          <bdi>{{ search }}</bdi>
        </template>
      </I18nT>
      <template v-else>{{ t('products.noneInCategoryHint') }}</template>
    </template>
  </VEmptyState>
  <template v-else-if="products && currency">
    <p role="status" class="mb-2">{{ t('products.found', { count: n(products.totalCount) }) }}</p>
    <VProgressLinear :active="productsQuery.isPlaceholderData.value" indeterminate class="mb-4" />
    <ProductGrid
      :products="products.items"
      :currency="currency"
      :aria-busy="productsQuery.isPlaceholderData.value"
    />
    <VPagination
      :model-value="page"
      :length="pageCount"
      class="mt-8"
      @update:model-value="goTo({ page: $event })"
    />
  </template>
  <ProductGridLoading v-else-if="!error" :count="defaultPageSize" />
</template>
