<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { VAlert } from 'vuetify/components/VAlert'
import { VBtn } from 'vuetify/components/VBtn'
import { VCard } from 'vuetify/components/VCard'
import { useLanguage } from '@/shared/i18n/useLanguage'
import { toReturnPath } from '@/shared/session/returnPath'
import { useSessionStore } from '@/shared/session/sessionStore'
import DeliveryArt from '@/shared/ui/DeliveryArt.vue'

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
  <VCard class="panel gate mx-auto mt-sm-8">
    <div class="bg-hero picture"><DeliveryArt class="art" /></div>
    <div class="pa-6 pa-sm-10">
      <h1>{{ t('session.signIn') }}</h1>
      <VAlert v-if="session.problem" type="error" class="my-4">
        {{ t(`session.${session.problem}`) }}
      </VAlert>
      <p class="mt-2 mb-6">{{ t('session.signInHint') }}</p>
      <VBtn
        color="primary"
        size="large"
        block
        :loading="session.isChecking || isLeaving"
        @click="signIn"
      >
        {{ t('session.signIn') }}
      </VBtn>
    </div>
  </VCard>
</template>

<style scoped>
.gate {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 320px), 1fr));
  max-width: 920px;
}

.picture {
  display: grid;
  place-items: center;
  padding: 24px;
}

.art {
  max-width: 340px;
}
</style>
