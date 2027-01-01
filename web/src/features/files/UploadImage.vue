<script setup lang="ts">
import { useQueryClient } from '@tanstack/vue-query'
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { VBtn } from 'vuetify/components/VBtn'
import { VFileInput } from 'vuetify/components/VFileInput'
import { VProgressLinear } from 'vuetify/components/VProgressLinear'
import { setProductImage, uploadFile } from '@/shared/api/generated/api'
import { PRODUCTS_KEY } from '@/shared/api/queryRules'
import { useChange } from '@/shared/api/useChange'
import { config } from '@/shared/config'
import { useFormats } from '@/shared/i18n/useFormats'
import ChangeError from '@/shared/ui/ChangeError.vue'
import { PRODUCT_FILES_KEY, PRODUCT_KEY, PRODUCT_OWNER, UPLOAD_IMAGE } from './productFiles'
import { safeFileName } from './safeFileName'

const { productId } = defineProps<{ productId: string }>()

const { imageTypes, maxBytes } = config.upload

const { t, n } = useI18n()
const { formatFileSize } = useFormats()
const queryClient = useQueryClient()

const chosen = ref<File | null>(null)
/** The part that is sent, from 0 to 1. */
const share = ref(0)
/** The file is in the API, but it is not the picture of the product yet. */
const uploadedId = ref<string>()

/** Saves the user a useless upload. The API checks again, and it alone sees the content (ADR-0012). */
const problem = computed(() => {
  if (!chosen.value) {
    return undefined
  }
  const { type, size } = chosen.value
  if (!imageTypes.some((allowed) => allowed === type)) {
    return t('files.typeNotAllowed')
  }
  return size > maxBytes ? t('files.tooLarge', { max: formatFileSize(maxBytes) }) : undefined
})

function readAgain(...keys: string[]) {
  for (const key of keys) {
    void queryClient.invalidateQueries({ queryKey: [key] })
  }
}

const { run, reset, error, isPending, isSuccess, secondsLeft } = useChange({
  name: UPLOAD_IMAGE,
  send: async (image: File) => {
    uploadedId.value ??= await upload(image)
    return setProductImage(productId, { fileId: uploadedId.value })
  },
  onSuccess: () => {
    chosen.value = null
    readAgain(PRODUCT_FILES_KEY, PRODUCT_KEY, PRODUCTS_KEY)
  },
  // A refused file has a record too.
  onFailure: () => readAgain(PRODUCT_FILES_KEY),
})

async function upload(image: File) {
  const { id = '' } = await uploadFile(
    { File: image, ...PRODUCT_OWNER, EntityId: productId },
    { onUploadProgress: (sent) => (share.value = sent) },
  )
  return id
}

// Another file is another try. After a 429 the message stays: its time counts for every file.
watch(chosen, (file) => {
  if (file) {
    uploadedId.value = undefined
    if (secondsLeft.value === 0) {
      reset()
    }
  }
})

function start() {
  if (chosen.value && !problem.value) {
    share.value = uploadedId.value ? 1 : 0
    run(chosen.value)
  }
}
</script>

<template>
  <p>{{ t('files.uploadHint') }}</p>
  <VFileInput
    v-model="chosen"
    :label="t('files.image')"
    :hint="t('files.imageHint', { size: formatFileSize(maxBytes) })"
    persistent-hint
    :error-messages="problem ?? []"
    :accept="imageTypes.join()"
    :disabled="isPending"
    class="my-4"
  >
    <!-- The kit writes the name without a direction of its own. -->
    <template v-if="chosen" #selection>
      <bdi class="text-break">{{ safeFileName(chosen.name, t('files.nameless')) }}</bdi>
    </template>
  </VFileInput>

  <VProgressLinear
    v-if="isPending"
    :model-value="share * 100"
    :indeterminate="share === 1"
    :aria-label="t('files.upload')"
  />
  <p v-if="isPending && share < 1" class="my-4">
    {{ t('files.uploading', { percent: n(share, { style: 'percent' }) }) }}
  </p>
  <!-- It is always there: a screen reader reads only what changes in it. -->
  <div role="status">
    <p v-if="isPending && share === 1" class="my-4">{{ t('files.checking') }}</p>
    <p v-if="isSuccess" class="my-4">{{ t('files.done') }}</p>
  </div>
  <ChangeError v-if="error" :error="error" :seconds-left="secondsLeft">
    <p v-if="uploadedId" class="mt-2">{{ t('files.notSet') }}</p>
  </ChangeError>

  <VBtn
    color="primary"
    size="large"
    :loading="isPending"
    :disabled="!chosen || problem !== undefined || secondsLeft > 0"
    @click="start"
  >
    {{ t('files.upload') }}
  </VBtn>
</template>
