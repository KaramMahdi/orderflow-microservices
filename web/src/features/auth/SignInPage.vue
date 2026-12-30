<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { VAlert } from 'vuetify/components/VAlert'
import { VBtn } from 'vuetify/components/VBtn'
import { useLanguage } from '@/shared/i18n/useLanguage'
import { toReturnPath } from '@/shared/session/returnPath'
import { useSessionStore } from '@/shared/session/sessionStore'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const session = useSessionStore()
const { language } = useLanguage()
const isLeaving = ref(false)

// Whoever is signed in already has nothing to do here, also when that is found out a moment later.
watch(
  () => session.user,
  (user) => {
    if (user) {
      router.replace(toReturnPath(route.query['returnTo']))
    }
  },
  { immediate: true },
)

async function signIn() {
  isLeaving.value = true
  await session.signIn(toReturnPath(route.query['returnTo']), language.value)
  isLeaving.value = false
}

/** With "back" on the page of Keycloak, the browser can show this page again just as it was left. */
function stopLeaving() {
  isLeaving.value = false
}

onMounted(() => window.addEventListener('pageshow', stopLeaving))
onBeforeUnmount(() => window.removeEventListener('pageshow', stopLeaving))
</script>

<template>
  <h1>{{ t('session.signIn') }}</h1>
  <VAlert v-if="session.problem" type="error" class="my-4">
    {{ t(`session.${session.problem}`) }}
  </VAlert>
  <p class="my-4">{{ t('session.signInHint') }}</p>
  <VBtn color="primary" :loading="session.isChecking || isLeaving" @click="signIn">
    {{ t('session.signIn') }}
  </VBtn>
</template>
