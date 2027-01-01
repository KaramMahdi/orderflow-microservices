<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import DeliveryArt from '@/shared/ui/DeliveryArt.vue'

const { t } = useI18n()
</script>

<template>
  <div class="hero bg-hero">
    <div>
      <h1>{{ t('navigation.products') }}</h1>
      <p class="tagline">{{ t('products.tagline') }}</p>
    </div>
    <DeliveryArt class="art" />
  </div>
</template>

<style scoped>
/* The filters lie over its lower edge. */
.hero {
  display: flex;
  gap: 16px;
  align-items: center;
  justify-content: space-between;
  padding: clamp(20px, 3vw, 36px) clamp(20px, 4vw, 52px) 68px;
  margin-block-end: -44px;
  border-radius: 24px;
}

.hero h1 {
  font-size: clamp(1.875rem, 1.3rem + 2.4vw, 3.125rem);
}

.tagline {
  max-width: 30ch;
  font-size: clamp(0.9375rem, 0.85rem + 0.5vw, 1.1875rem);
  line-height: 1.7;
  text-wrap: balance;
}

.art {
  flex: 0 1 430px;
  min-width: 150px;
}
</style>
