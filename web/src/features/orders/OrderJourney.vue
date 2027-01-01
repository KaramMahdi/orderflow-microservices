<script setup lang="ts">
import { computed } from 'vue'
import { VIcon } from 'vuetify/components/VIcon'
import { OrderStatus } from '@/shared/api/generated/api.schemas'

/** How far the order is. Only for the eye: the status is always written next to it. */
const { status = undefined } = defineProps<{ status?: OrderStatus | undefined }>()

const STEPS = [
  { status: OrderStatus.Placed, icon: '$newOrder' },
  { status: OrderStatus.Confirmed, icon: '$payment' },
  { status: OrderStatus.Paid, icon: '$confirmed' },
]

const reached = computed(() => STEPS.findIndex((step) => step.status === status))
</script>

<template>
  <div v-if="reached >= 0" class="journey" aria-hidden="true">
    <template v-for="(step, index) in STEPS" :key="step.status">
      <span v-if="index > 0" :class="['way', { done: index <= reached }]"></span>
      <span :class="['stop', { done: index <= reached, here: index === reached }]">
        <VIcon :icon="step.icon" size="22" />
      </span>
    </template>
  </div>
</template>

<style scoped>
.journey {
  display: flex;
  gap: 8px;
  align-items: center;
  width: min(100%, 420px);
}

.way {
  flex: 1;
  height: 0;
  border-block-start: 3px dotted rgba(var(--v-border-color), 0.3);
}

.way.done {
  border-color: rgb(var(--v-theme-primary));
}

.stop {
  display: grid;
  flex-shrink: 0;
  place-items: center;
  width: 44px;
  height: 44px;
  color: rgba(var(--v-theme-on-surface), var(--v-medium-emphasis-opacity));
  border: 1.5px solid rgba(var(--v-border-color), 0.2);
  border-radius: 50%;
}

.stop.done {
  color: rgb(var(--v-theme-on-primary));
  background: rgb(var(--v-theme-primary));
  border-color: transparent;
}

/* Where the order is now. */
.stop.here {
  outline: 4px solid rgba(var(--v-theme-primary), 0.2);
  animation: reach calc(var(--arrival) * 1.5) ease-out backwards;
}

@keyframes reach {
  from {
    transform: scale(0.6);
  }
}
</style>
