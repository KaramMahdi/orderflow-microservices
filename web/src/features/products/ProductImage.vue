<script setup lang="ts">
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { VImg } from 'vuetify/components/VImg'
import { VResponsive } from 'vuetify/components/VResponsive'
import { VSkeletonLoader } from 'vuetify/components/VSkeletonLoader'
import { getDownloadFileUrl } from '@/shared/api/generated/api'
import { config } from '@/shared/config'

const ASPECT_RATIO = 4 / 3

const { name, fileId } = defineProps<{
  name: string
  fileId: string | null | undefined
}>()

const { t } = useI18n()
const isBroken = ref(false)

/** The browser loads it without a token: the images of products are public (ADR-0011). */
function toAddress(id: string) {
  return new URL(getDownloadFileUrl(id), config.api.origin).href
}
</script>

<template>
  <!-- The place has its size before the image is there, and VImg loads it only when it comes into view. -->
  <VImg
    v-if="fileId && !isBroken"
    :src="toAddress(fileId)"
    :alt="t('products.image', { name })"
    :aspect-ratio="ASPECT_RATIO"
    cover
    @error="isBroken = true"
  >
    <template #placeholder>
      <VSkeletonLoader type="image" boilerplate class="fill-height" />
    </template>
  </VImg>
  <VResponsive
    v-else
    :aspect-ratio="ASPECT_RATIO"
    aria-hidden="true"
    class="bg-blue-lighten-5"
    content-class="d-flex align-center justify-center"
  >
    <span class="text-display-large text-blue-lighten-2">{{ Array.from(name)[0] }}</span>
  </VResponsive>
</template>
