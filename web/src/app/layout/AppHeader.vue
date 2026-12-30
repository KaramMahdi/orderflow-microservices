<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { VAppBar, VAppBarTitle } from 'vuetify/components/VAppBar'
import LanguageSwitch from './LanguageSwitch.vue'

const { t } = useI18n()
</script>

<template>
  <VAppBar color="primary">
    <VAppBarTitle>{{ t('app.name') }}</VAppBarTitle>

    <template #append>
      <LanguageSwitch />
    </template>
  </VAppBar>
</template>
