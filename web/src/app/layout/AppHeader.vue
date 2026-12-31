<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useDisplay } from 'vuetify'
import { VAppBar, VAppBarNavIcon, VAppBarTitle } from 'vuetify/components/VAppBar'
import { useSessionStore } from '@/shared/session/sessionStore'
import LanguageSwitch from './LanguageSwitch.vue'
import SessionButton from './SessionButton.vue'

const emit = defineEmits<{ toggleMenu: [] }>()

const { t } = useI18n()
const { mobile, xs } = useDisplay()
const session = useSessionStore()
</script>

<template>
  <VAppBar color="primary">
    <template v-if="mobile" #prepend>
      <VAppBarNavIcon :aria-label="t('navigation.label')" @click="emit('toggleMenu')" />
    </template>

    <!-- A narrow screen has no room for both, and would cut the title off after a letter or two. -->
    <VAppBarTitle v-if="!xs || !session.user">{{ t('app.name') }}</VAppBarTitle>

    <template #append>
      <SessionButton />
      <LanguageSwitch />
    </template>
  </VAppBar>
</template>
