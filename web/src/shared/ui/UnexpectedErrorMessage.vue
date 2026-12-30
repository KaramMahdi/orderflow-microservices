<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { VBtn } from 'vuetify/components/VBtn'
import { VSnackbar } from 'vuetify/components/VSnackbar'
import { useUnexpectedError } from './useUnexpectedError'

const NO_TIMEOUT = -1

const { t } = useI18n()
const { isVisible, correlationId, hide } = useUnexpectedError()
</script>

<template>
  <VSnackbar :model-value="isVisible" :timeout="NO_TIMEOUT" color="error">
    <p>{{ t('errors.unexpected') }}</p>
    <p v-if="correlationId">
      {{ t('errors.correlationId') }}
      <!-- The id is written from left to right, also inside Arabic text. -->
      <bdi dir="ltr">{{ correlationId }}</bdi>
    </p>

    <template #actions>
      <VBtn @click="hide">{{ t('actions.close') }}</VBtn>
    </template>
  </VSnackbar>
</template>
