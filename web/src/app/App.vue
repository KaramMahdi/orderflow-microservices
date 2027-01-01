<script setup lang="ts">
import { useDisplay } from 'vuetify'
import { VApp } from 'vuetify/components/VApp'
import { VContainer } from 'vuetify/components/VGrid'
import { VMain } from 'vuetify/components/VMain'
import UnexpectedErrorMessage from '@/shared/ui/UnexpectedErrorMessage.vue'
import AppDock from './layout/AppDock.vue'
import AppHeader from './layout/AppHeader.vue'

const { mobile } = useDisplay()
</script>

<template>
  <VApp>
    <AppHeader />
    <AppDock v-if="mobile" />
    <VMain>
      <VContainer class="page">
        <RouterView v-slot="{ Component, route }">
          <!-- Another screen comes in with a movement. Another search or another page of a list does not. -->
          <div v-if="Component" :key="route.matched[0]?.path ?? ''" class="screen">
            <component :is="Component" />
          </div>
        </RouterView>
      </VContainer>
    </VMain>
    <UnexpectedErrorMessage />
  </VApp>
</template>

<style scoped>
.page {
  max-width: 1280px;
  padding: 24px clamp(16px, 3vw, 32px) 48px;
}

.screen {
  animation: arrive var(--arrival) ease-out;
}

@keyframes arrive {
  from {
    opacity: 0;
  }
}
</style>
