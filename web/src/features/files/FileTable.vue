<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { VBtn } from 'vuetify/components/VBtn'
import { VChip } from 'vuetify/components/VChip'
import { VTable } from 'vuetify/components/VTable'
import { FileStatus, type FileRecordAdminDto } from '@/shared/api/generated/api.schemas'
import { useFormats } from '@/shared/i18n/useFormats'
import { statusColor, statusKey } from './fileStatus'
import { safeFileName } from './safeFileName'

const { files, downloadingId = undefined } = defineProps<{
  files: FileRecordAdminDto[]
  downloadingId?: string | undefined
}>()
const emit = defineEmits<{ download: [file: FileRecordAdminDto] }>()

const { t } = useI18n()
const { formatFileSize, formatServerTime } = useFormats()

const nameOf = ({ originalName }: FileRecordAdminDto) =>
  safeFileName(originalName, t('files.nameless'))
</script>

<template>
  <VTable class="data-table my-4">
    <thead>
      <tr>
        <th scope="col">{{ t('files.name') }}</th>
        <th scope="col">{{ t('files.statusTitle') }}</th>
        <th scope="col">{{ t('files.size') }}</th>
        <th scope="col">{{ t('files.date') }}</th>
        <th scope="col">{{ t('files.download') }}</th>
      </tr>
    </thead>
    <tbody>
      <tr v-for="file in files" :key="file.id">
        <td class="py-2 text-break" :data-label="t('files.name')">
          <bdi>{{ nameOf(file) }}</bdi>
        </td>
        <td :data-label="t('files.statusTitle')">
          <VChip :color="statusColor(file.status)">{{ t(statusKey(file.status)) }}</VChip>
        </td>
        <td class="text-no-wrap" :data-label="t('files.size')">
          <!-- The API knows the size after it has saved the file. -->
          <bdi v-if="file.sizeBytes">{{ formatFileSize(file.sizeBytes) }}</bdi>
        </td>
        <td :data-label="t('files.date')">
          <bdi v-if="file.creationTime">{{ formatServerTime(file.creationTime) }}</bdi>
        </td>
        <td :data-label="t('files.download')">
          <VBtn
            v-if="file.status === FileStatus.Active"
            variant="outlined"
            :aria-label="t('files.downloadName', { name: nameOf(file) })"
            :loading="downloadingId === file.id"
            @click="emit('download', file)"
          >
            {{ t('files.download') }}
          </VBtn>
        </td>
      </tr>
    </tbody>
  </VTable>
</template>
