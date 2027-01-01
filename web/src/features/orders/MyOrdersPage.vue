<script setup lang="ts">
import { keepPreviousData, useQuery } from '@tanstack/vue-query'
import { computed, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { VAlert } from 'vuetify/components/VAlert'
import { VBtn } from 'vuetify/components/VBtn'
import { VEmptyState } from 'vuetify/components/VEmptyState'
import { VPagination } from 'vuetify/components/VPagination'
import { VProgressLinear } from 'vuetify/components/VProgressLinear'
import { ApiError } from '@/shared/api/ApiError'
import { ErrorCode } from '@/shared/api/errorCode'
import { errorText } from '@/shared/api/errorText'
import { getMyOrders } from '@/shared/api/generated/api'
import { config } from '@/shared/config'
import { useLanguage } from '@/shared/i18n/useLanguage'
import ParcelArt from '@/shared/ui/ParcelArt.vue'
import { FIRST_PAGE, readPage } from '@/shared/ui/pageAddress'
import { useRefresh } from '@/shared/ui/useRefresh'
import { liveOrders } from './liveOrders'
import OrderTable from './OrderTable.vue'

const { defaultPageSize } = config.paging

const { t } = useI18n()
const { language } = useLanguage()
const route = useRoute()
const router = useRouter()
const { path } = route

// The address changes a moment before the page is closed. Without this check, it would ask for the first page again.
const page = computed<number>((before) =>
  before && route.path !== path ? before : readPage(route.query),
)

const {
  data: orders,
  error,
  isPlaceholderData,
  refetch,
} = useQuery({
  queryKey: ['my-orders', page, language],
  queryFn: async ({ signal }) => {
    const paging = { PageNumber: page.value, PageSize: defaultPageSize }
    return { ...(await getMyOrders(paging, { signal })), page: paging.PageNumber }
  },
  placeholderData: keepPreviousData,
  ...liveOrders(({ items }: Awaited<ReturnType<typeof getMyOrders>>) => items),
})
const { isRefreshing, refresh } = useRefresh(refetch)

const pageCount = computed(() => Math.ceil((orders.value?.totalCount ?? 0) / defaultPageSize))
/** The API does not know a user who has not given the details yet. That one has no orders either. */
const isUnknownCustomer = computed(
  () => error.value instanceof ApiError && error.value.code === ErrorCode.NotFound,
)

function goTo(target: number) {
  router.push({ query: target === FIRST_PAGE ? {} : { page: target } })
}

// An old link can name a page that is no longer there. The rows of the page before say nothing about it.
watch([orders, page], ([list, current]) => {
  if (list?.page === current && pageCount.value > 0 && current > pageCount.value) {
    router.replace({ query: { page: pageCount.value } })
  }
})
</script>

<template>
  <h1 class="mb-4">{{ t('navigation.myOrders') }}</h1>

  <VEmptyState
    v-if="isUnknownCustomer || orders?.totalCount === 0"
    :title="t('orders.none')"
    :text="t('orders.noneHint')"
  >
    <template #media><ParcelArt class="empty-art" /></template>
    <template #actions>
      <VBtn color="primary" :to="config.paths.createOrder">{{ t('navigation.createOrder') }}</VBtn>
    </template>
  </VEmptyState>
  <template v-else>
    <VAlert v-if="error" type="error" class="my-4">{{ errorText(error, t) }}</VAlert>
    <VBtn variant="tonal" color="primary" :loading="isRefreshing" @click="refresh">
      {{ t(error && !orders ? 'actions.tryAgain' : 'orders.refresh') }}
    </VBtn>
    <template v-if="orders">
      <VProgressLinear :active="isPlaceholderData" indeterminate class="mt-4" />
      <OrderTable :orders="orders.items" :aria-busy="isPlaceholderData" />
      <VPagination
        :model-value="page"
        :length="pageCount"
        class="mt-4"
        @update:model-value="goTo"
      />
    </template>
    <VProgressLinear
      v-else-if="!error"
      indeterminate
      class="mt-4"
      :aria-label="t('actions.loading')"
    />
  </template>
</template>
