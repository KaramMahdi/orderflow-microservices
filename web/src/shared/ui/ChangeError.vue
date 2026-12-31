<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { VAlert } from 'vuetify/components/VAlert'
import { errorText } from '@/shared/api/errorText'

/** Why a change did not work, and how long the user has to wait for the next try. */
const { error, secondsLeft } = defineProps<{
  error: Error
  secondsLeft: number
}>()

defineSlots<{ default?: () => unknown }>()

const { t, n } = useI18n()
</script>

<template>
  <VAlert :type="secondsLeft ? 'warning' : 'error'" class="my-4">
    <!-- The message stays in its language when the user switches, so it has its own direction. -->
    <bdi>{{ errorText(error, t) }}</bdi>
    <slot />
  </VAlert>
  <!-- Outside the alert: a screen reader would read the whole alert again with every second. -->
  <p v-if="secondsLeft" role="timer" class="my-4">
    {{ t('actions.secondsLeft', { count: n(secondsLeft) }) }}
  </p>
</template>
