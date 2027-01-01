<script setup lang="ts">
import { ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { VCard } from 'vuetify/components/VCard'
import { VCol, VRow } from 'vuetify/components/VGrid'
import { VListItem } from 'vuetify/components/VList'
import { VSelect } from 'vuetify/components/VSelect'
import { VTextField } from 'vuetify/components/VTextField'
import type { CategoryDto } from '@/shared/api/generated/api.schemas'
import { config } from '@/shared/config'
import { textDirection } from '@/shared/ui/textDirection'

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
  <VCard class="panel filters pa-4 pa-sm-5 mb-6">
    <VRow>
      <VCol cols="12" md="6">
        <!-- The native event "change" comes with Enter, and when the user leaves the field. -->
        <VTextField
          v-model="draft"
          :label="t('products.search')"
          :hint="t('products.searchHint')"
          persistent-hint
          :dir="textDirection(draft)"
          prepend-inner-icon="$search"
          @change="submit"
        >
          <!-- With this slot, the kit pads a box around the input, which keeps the direction of the page: the padding is not the same
            on both sides, and a text of the other direction would touch the edge. -->
          <template #default />
        </VTextField>
      </VCol>
      <VCol cols="12" sm="8" md="4">
        <VSelect
          v-model="category"
          :items="categories"
          item-title="name"
          item-value="id"
          :label="t('products.category')"
          hide-details
        >
          <template #selection="{ item }">
            <bdi>{{ item.name }}</bdi>
          </template>
          <template #item="{ props: itemProps, item }">
            <VListItem v-bind="itemProps">
              <template #title>
                <bdi class="text-wrap">{{ item.name }}</bdi>
              </template>
            </VListItem>
          </template>
        </VSelect>
      </VCol>
      <VCol cols="12" sm="4" md="2">
        <VSelect
          v-model="currency"
          :items="currencies"
          :label="t('products.currency')"
          hide-details
        />
      </VCol>
    </VRow>
  </VCard>
</template>

<style scoped>
.filters {
  margin-inline: clamp(10px, 2.4vw, 32px);
}
</style>
