<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useDisplay } from 'vuetify'
import { VAppBar } from 'vuetify/components/VAppBar'
import { config } from '@/shared/config'
import AppearanceMenu from './AppearanceMenu.vue'
import AppMenu from './AppMenu.vue'
import BrandMark from './BrandMark.vue'
import LanguageSwitch from './LanguageSwitch.vue'
import SessionButton from './SessionButton.vue'

const { t } = useI18n()
const { mobile, xs } = useDisplay()
</script>

<template>
  <VAppBar flat color="surface" class="bar">
    <RouterLink :to="config.paths.products" class="brand" :aria-label="t('app.name')">
      <BrandMark />
      <!-- A narrow screen has no room for the name: the logo stands for it. -->
      <span v-if="!xs">{{ t('app.name') }}</span>
    </RouterLink>

    <AppMenu v-if="!mobile" class="mx-auto" />

    <div class="d-flex align-center ms-auto ga-1 actions">
      <AppearanceMenu />
      <LanguageSwitch />
      <SessionButton />
    </div>
  </VAppBar>
</template>

<style scoped>
.bar {
  padding-block-start: env(safe-area-inset-top);
  border-block-end: var(--line);
}

.bar :deep(.v-toolbar__content) {
  max-width: 1280px;
  padding-inline: clamp(12px, 2.6vw, 32px);
  margin-inline: auto;
}

.brand {
  display: flex;
  gap: 10px;
  align-items: center;
  font-size: 1.125rem;
  font-weight: 600;
  color: inherit;
  text-decoration: none;
  border-radius: 6px;
}

.actions {
  min-width: 0;
}
</style>
