<script setup lang="ts">
import { ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { VCol, VRow } from 'vuetify/components/VGrid'
import { VSelect } from 'vuetify/components/VSelect'
import { VTextField } from 'vuetify/components/VTextField'
import type { CategoryDto } from '@/shared/api/generated/api.schemas'
import { config } from '@/shared/config'

const { search, categories, currencies } = defineProps<{
  search: string
  categories: CategoryDto[]
  currencies: string[]
}>()

/** Null during a search, which looks in all categories, and until the lists are there. */
const category = defineModel<string | null>('category', { required: true })
const currency = defineModel<string | null>('currency', { required: true })
const emit = defineEmits<{ search: [text: string] }>()

const { t } = useI18n()
const draft = ref(search)
let timer: ReturnType<typeof setTimeout> | undefined

function submit() {
  clearTimeout(timer)
  if (draft.value.trim() !== search) {
    emit('search', draft.value.trim())
  }
}

watch(draft, (_, __, onCleanup) => {
  timer = setTimeout(submit, config.search.debounceMs)
  onCleanup(() => clearTimeout(timer))
})

// "Back" and the choice of a category change the search too. A space that the user has just typed stays.
watch(
  () => search,
  (text) => {
    if (text !== draft.value.trim()) {
      draft.value = text
    }
  },
)
</script>

<template>
  <!-- The native event "change" comes with Enter, and when the user leaves the field. -->
  <VTextField
    v-model="draft"
    :label="t('products.search')"
    :hint="t('products.searchHint')"
    persistent-hint
    prepend-inner-icon="$search"
    variant="outlined"
    rounded="lg"
    class="mb-4"
    @change="submit"
  />
  <VRow>
    <VCol cols="12" sm="8">
      <VSelect
        v-model="category"
        :items="categories"
        item-title="name"
        item-value="id"
        :label="t('products.category')"
        variant="outlined"
        rounded="lg"
      />
    </VCol>
    <VCol cols="12" sm="4">
      <VSelect
        v-model="currency"
        :items="currencies"
        :label="t('products.currency')"
        variant="outlined"
        rounded="lg"
      />
    </VCol>
  </VRow>
</template>
