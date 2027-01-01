<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { VBtn } from 'vuetify/components/VBtn'
import { useMenuItems } from './useMenuItems'

const { t } = useI18n()
const items = useMenuItems()
</script>

<template>
  <nav :aria-label="t('navigation.label')" class="d-flex ga-1">
    <VBtn
      v-for="{ path, titleKey, icon } in items"
      :key="path"
      :to="path"
      :prepend-icon="icon"
      color="primary"
      variant="text"
    >
      {{ t(titleKey) }}
    </VBtn>
  </nav>
</template>
