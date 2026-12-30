<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'

// Only the name of a screen that is not built yet. Each milestone replaces it with its screen; the last one deletes it.
const { t } = useI18n()
const route = useRoute()
</script>

<template>
  <h1 v-if="route.meta.titleKey">{{ t(route.meta.titleKey) }}</h1>
</template>
