<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { VCol, VRow } from 'vuetify/components/VGrid'
import { VSkeletonLoader } from 'vuetify/components/VSkeletonLoader'

const { count } = defineProps<{ count: number }>()

const { t } = useI18n()
</script>

<template>
  <!-- One text for screen readers, not one for every card. -->
  <p role="status" class="d-sr-only">{{ t('$vuetify.loading') }}</p>
  <VRow aria-hidden="true">
    <VCol v-for="card in count" :key="card" cols="12" sm="6" md="4" lg="3">
      <VSkeletonLoader type="card" rounded="xl" />
    </VCol>
  </VRow>
</template>
