<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { VBtn } from 'vuetify/components/VBtn'
import type { Language } from '@/shared/i18n/languages'
import { useLanguage } from '@/shared/i18n/useLanguage'

const { t } = useI18n()
const { language, changeLanguage } = useLanguage()

const otherLanguage = computed<Language>(() => (language.value === 'en' ? 'ar' : 'en'))
</script>

<template>
  <!-- The other language is named in that language, so whoever does not read this one finds it. -->
  <VBtn :lang="otherLanguage" @click="changeLanguage(otherLanguage)">
    {{ t(`language.${otherLanguage}`) }}
  </VBtn>
</template>
