<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { VBtn } from 'vuetify/components/VBtn'
import { VBtnToggle } from 'vuetify/components/VBtnToggle'
import { VCard } from 'vuetify/components/VCard'
import { VMenu } from 'vuetify/components/VMenu'
import { VRadio } from 'vuetify/components/VRadio'
import { VRadioGroup } from 'vuetify/components/VRadioGroup'
import { MODES, PALETTES, toThemeName } from '@/shared/ui/themes'
import { useAppearance } from '@/shared/ui/useAppearance'

const { t } = useI18n()
const { appearance, changeAppearance } = useAppearance()
</script>

<template>
  <VMenu :close-on-content-click="false" location="bottom end" offset="12">
    <template #activator="{ props: menuProps }">
      <!-- The kit would announce a menu, but what opens has fields. -->
      <VBtn
        v-bind="menuProps"
        icon="$color"
        aria-haspopup="dialog"
        :aria-label="t('appearance.title')"
      />
    </template>

    <VCard role="dialog" class="panel pa-4" width="280" :aria-label="t('appearance.title')">
      <VBtnToggle
        role="group"
        :model-value="appearance.mode"
        mandatory
        divided
        color="primary"
        class="w-100 mb-4"
        :aria-label="t('appearance.mode')"
        @update:model-value="changeAppearance({ mode: $event })"
      >
        <VBtn
          v-for="mode in MODES"
          :key="mode"
          :value="mode"
          :aria-pressed="appearance.mode === mode"
          :prepend-icon="`$${mode}`"
          class="flex-grow-1"
        >
          {{ t(`appearance.${mode}`) }}
        </VBtn>
      </VBtnToggle>

      <VRadioGroup
        :model-value="appearance.palette"
        :label="t('appearance.palette')"
        hide-details
        color="primary"
        @update:model-value="changeAppearance({ palette: $event ?? appearance.palette })"
      >
        <VRadio v-for="palette in PALETTES" :key="palette" :value="palette">
          <template #label>
            <!-- With the class of its theme, the dot has the colour that it stands for. -->
            <span
              :class="`dot bg-primary v-theme--${toThemeName({ ...appearance, palette })}`"
              aria-hidden="true"
            ></span>
            {{ t(`appearance.palettes.${palette}`) }}
          </template>
        </VRadio>
      </VRadioGroup>
    </VCard>
  </VMenu>
</template>

<style scoped>
.dot {
  width: 20px;
  height: 20px;
  margin-inline-end: 10px;
  border-radius: 50%;
}
</style>
