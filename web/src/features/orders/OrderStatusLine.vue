<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { VChip } from 'vuetify/components/VChip'
import type { OrderStatus } from '@/shared/api/generated/api.schemas'
import { statusColor, statusKey } from './orderStatus'

const { status = undefined } = defineProps<{ status?: OrderStatus | undefined }>()

const { t } = useI18n()
</script>

<template>
  <VChip :color="statusColor(status)">{{ t(statusKey(status)) }}</VChip>
</template>
