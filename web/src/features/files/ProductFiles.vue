<script setup lang="ts">
import { keepPreviousData, useQuery } from '@tanstack/vue-query'
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { VAlert } from 'vuetify/components/VAlert'
import { VBtn } from 'vuetify/components/VBtn'
import { VPagination } from 'vuetify/components/VPagination'
import { VProgressLinear } from 'vuetify/components/VProgressLinear'
import { errorText } from '@/shared/api/errorText'
import { followChanges } from '@/shared/api/followChanges'
import { getFiles } from '@/shared/api/generated/api'
import {
  FileStatus,
  type PagedResultDtoOfFileRecordAdminDto,
} from '@/shared/api/generated/api.schemas'
import { config } from '@/shared/config'
import { useLanguage } from '@/shared/i18n/useLanguage'
import ChangeError from '@/shared/ui/ChangeError.vue'
import { FIRST_PAGE } from '@/shared/ui/pageAddress'
import { countPages } from '@/shared/ui/usePageCount'
import { useRefresh } from '@/shared/ui/useRefresh'
import FileTable from './FileTable.vue'
import { PRODUCT_FILES_KEY, PRODUCT_OWNER } from './productFiles'
import { useDownload } from './useDownload'

const { productId } = defineProps<{ productId: string }>()

const { defaultPageSize } = config.paging

const { t } = useI18n()
const { language } = useLanguage()

const page = ref(FIRST_PAGE)
const {
  data: files,
  error,
  isPlaceholderData,
  refetch,
} = useQuery({
  queryKey: [PRODUCT_FILES_KEY, () => productId, page, language],
  queryFn: ({ signal }) =>
    getFiles(
      {
        ...PRODUCT_OWNER,
        EntityId: productId,
        PageNumber: page.value,
        PageSize: defaultPageSize,
      },
      { signal },
    ),
  placeholderData: keepPreviousData,
  // A file leaves "Pending" with the answer to its upload, or later with the job of the API that ends old ones.
  ...followChanges(({ items }: PagedResultDtoOfFileRecordAdminDto) =>
    items.some(({ status }) => status === FileStatus.Pending),
  ),
})
const { isRefreshing, refresh } = useRefresh(refetch)
const pageCount = computed(() => countPages(files.value?.totalCount))

const { download, downloadingId, error: downloadError, secondsLeft } = useDownload()
</script>

<template>
  <h2 class="text-title-large mt-8 mb-4">{{ t('files.list') }}</h2>

  <VAlert v-if="error" type="error" class="my-4">{{ errorText(error, t) }}</VAlert>
  <VBtn variant="tonal" color="primary" :loading="isRefreshing" @click="refresh">
    {{ t(error && !files ? 'actions.tryAgain' : 'files.refresh') }}
  </VBtn>
  <ChangeError v-if="downloadError" :error="downloadError" :seconds-left="secondsLeft" />

  <p v-if="files?.totalCount === 0" class="my-4">{{ t('files.none') }}</p>
  <template v-else-if="files">
    <VProgressLinear :active="isPlaceholderData" indeterminate class="mt-4" />
    <FileTable
      :files="files.items"
      :downloading-id="downloadingId"
      :aria-busy="isPlaceholderData"
      @download="download"
    />
    <VPagination v-if="pageCount > 1" v-model="page" :length="pageCount" />
  </template>
  <VProgressLinear
    v-else-if="!error"
    indeterminate
    class="mt-4"
    :aria-label="t('actions.loading')"
  />
</template>
