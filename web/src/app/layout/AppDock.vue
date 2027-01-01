<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { VBottomNavigation } from 'vuetify/components/VBottomNavigation'
import { VBtn } from 'vuetify/components/VBtn'
import { useMenuItems } from './useMenuItems'

const { t } = useI18n()
const items = useMenuItems()
</script>

<template>
  <!-- The menu of a phone and a tablet: at the lower edge, where the thumb is. -->
  <VBottomNavigation
    tag="nav"
    grow
    :elevation="0"
    bg-color="surface"
    color="primary"
    :aria-label="t('navigation.label')"
    class="dock"
  >
    <VBtn v-for="{ path, titleKey, icon } in items" :key="path" :to="path" :prepend-icon="icon">
      {{ t(titleKey) }}
    </VBtn>
  </VBottomNavigation>
</template>

<style scoped>
.dock {
  box-sizing: content-box;
  padding-block-end: env(safe-area-inset-bottom);
  border-block-start: var(--line);
}

.dock :deep(.v-btn) {
  flex: 1 1 0;
  min-width: 0;
  max-width: 140px;
  padding-inline: 4px;
  font-size: 0.75rem;
  border-radius: 0;
}

.dock :deep(.v-btn__content) {
  line-height: 1.3;
  white-space: normal;
}
</style>
