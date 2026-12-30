<script setup lang="ts">
import { ref } from 'vue'
import { VApp } from 'vuetify/components/VApp'
import { VContainer } from 'vuetify/components/VGrid'
import { VMain } from 'vuetify/components/VMain'
import UnexpectedErrorMessage from '@/shared/ui/UnexpectedErrorMessage.vue'
import AppHeader from './layout/AppHeader.vue'
import AppMenu from './layout/AppMenu.vue'

const isMenuOpen = ref<boolean | null>(null)
</script>

<template>
  <VApp>
    <AppHeader @toggle-menu="isMenuOpen = !isMenuOpen" />
    <AppMenu v-model="isMenuOpen" />
    <VMain>
      <VContainer>
        <RouterView />
      </VContainer>
    </VMain>
    <UnexpectedErrorMessage />
  </VApp>
</template>
