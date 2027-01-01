<script setup lang="ts">
import { useIsMutating, useQuery } from '@tanstack/vue-query'
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { VAlert } from 'vuetify/components/VAlert'
import { VBtn } from 'vuetify/components/VBtn'
import { VCard } from 'vuetify/components/VCard'
import { VCol, VRow } from 'vuetify/components/VGrid'
import { VProgressLinear } from 'vuetify/components/VProgressLinear'
import { errorText } from '@/shared/api/errorText'
import { getProduct } from '@/shared/api/generated/api'
import type { ProductListItemDto } from '@/shared/api/generated/api.schemas'
import { useLanguage } from '@/shared/i18n/useLanguage'
import { readText } from '@/shared/ui/pageAddress'
import ProductImage from '@/shared/ui/ProductImage.vue'
import ProductPicker from '@/shared/ui/ProductPicker.vue'
import ProductFiles from './ProductFiles.vue'
import { PRODUCT_KEY, UPLOAD_IMAGE } from './productFiles'
import UploadImage from './UploadImage.vue'

const { t } = useI18n()
const { language } = useLanguage()
const route = useRoute()
const router = useRouter()
const { path } = route

// The address changes a moment before the page is closed. Without this check, the page would lose its product first.
const productId = computed<string>((before) =>
  before !== undefined && route.path !== path ? before : readText(route.query, 'product'),
)

const {
  data: product,
  error,
  refetch,
} = useQuery({
  queryKey: [PRODUCT_KEY, productId, language],
  queryFn: ({ signal }) => getProduct(productId.value, { signal }),
  enabled: computed(() => productId.value !== ''),
  // Another language is no other product: the form must not go away.
  placeholderData: (before) => (before?.id === productId.value ? before : undefined),
})

/** The form belongs to one product, so the user stays with it until the answer is there. */
const uploads = useIsMutating({ mutationKey: [UPLOAD_IMAGE] })

function pick({ id }: ProductListItemDto) {
  router.push({ query: { product: id } })
}
</script>

<template>
  <h1 class="mb-4">{{ t('navigation.uploadImage') }}</h1>

  <ProductPicker
    :label="t('files.chooseProduct')"
    :describe="({ sku }) => sku"
    :disabled="uploads > 0"
    @pick="pick"
  />

  <VAlert v-if="error" type="error" class="my-4">
    {{ errorText(error, t) }}
    <template #append>
      <VBtn variant="outlined" @click="refetch()">{{ t('actions.tryAgain') }}</VBtn>
    </template>
  </VAlert>
  <template v-if="product">
    <h2 class="text-title-large mt-8 mb-4">
      <bdi>{{ product.name }}</bdi>
    </h2>
    <VRow>
      <VCol cols="12" sm="5" lg="4">
        <VCard class="panel">
          <ProductImage
            :key="product.imageFileId ?? ''"
            :name="product.name"
            :file-id="product.imageFileId"
          />
        </VCard>
      </VCol>
      <VCol cols="12" sm="7" lg="8">
        <VCard class="panel pa-4 pa-sm-6 h-100">
          <UploadImage :key="`upload-${productId}`" :product-id="productId" />
        </VCard>
      </VCol>
    </VRow>
    <ProductFiles :key="`files-${productId}`" :product-id="productId" />
  </template>
  <VProgressLinear
    v-else-if="productId && !error"
    indeterminate
    class="mt-4"
    :aria-label="t('actions.loading')"
  />
</template>
