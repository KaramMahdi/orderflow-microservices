<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { useDisplay } from 'vuetify'
import { VBtn } from 'vuetify/components/VBtn'
import { useSessionStore } from '@/shared/session/sessionStore'
import { toSignIn } from '../router'
import { SIGN_IN_ROUTE } from '../router/routes'

const { t } = useI18n()
const { xs } = useDisplay()
const route = useRoute()
const session = useSessionStore()
</script>

<template>
  <template v-if="session.user">
    <bdi class="mx-2 text-truncate">{{ session.user.name }}</bdi>
    <VBtn
      v-if="xs"
      class="sign-out"
      icon="$signOut"
      :aria-label="t('session.signOut')"
      @click="session.signOut"
    />
    <VBtn v-else class="sign-out" append-icon="$signOut" variant="tonal" @click="session.signOut">
      {{ t('session.signOut') }}
    </VBtn>
  </template>
  <VBtn
    v-else-if="route.name !== SIGN_IN_ROUTE"
    color="primary"
    variant="flat"
    :loading="session.isChecking"
    :to="toSignIn(route.fullPath)"
  >
    {{ t('session.signIn') }}
  </VBtn>
</template>

<style scoped>
/* The arrow goes out of the page, in both directions of reading. */
[dir='rtl'] .sign-out :deep(.v-icon) {
  transform: scaleX(-1);
}
</style>
