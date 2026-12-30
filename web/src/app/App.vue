<script setup lang="ts">
import { VApp } from 'vuetify/components/VApp'
import { VContainer } from 'vuetify/components/VGrid'
import { VMain } from 'vuetify/components/VMain'
import UnexpectedErrorMessage from '@/shared/ui/UnexpectedErrorMessage.vue'
import AppHeader from './layout/AppHeader.vue'
</script>

<template>
  <VApp>
    <AppHeader />
    <VMain>
      <VContainer>
        <RouterView />
      </VContainer>
    </VMain>
    <UnexpectedErrorMessage />
  </VApp>
</template>
