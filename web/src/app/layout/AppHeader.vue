<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useDisplay } from 'vuetify'
import { VAppBar, VAppBarNavIcon, VAppBarTitle } from 'vuetify/components/VAppBar'
import LanguageSwitch from './LanguageSwitch.vue'
import SessionButton from './SessionButton.vue'

const emit = defineEmits<{ toggleMenu: [] }>()

const { t } = useI18n()
const { mobile } = useDisplay()
</script>

<template>
  <VAppBar color="primary">
    <template v-if="mobile" #prepend>
      <VAppBarNavIcon :aria-label="t('navigation.label')" @click="emit('toggleMenu')" />
    </template>

    <VAppBarTitle>{{ t('app.name') }}</VAppBarTitle>

    <template #append>
      <SessionButton />
      <LanguageSwitch />
    </template>
  </VAppBar>
</template>
