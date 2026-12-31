import { onScopeDispose, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { downloadFile } from '@/shared/api/generated/api'
import type { FileRecordAdminDto } from '@/shared/api/generated/api.schemas'
import { useChange } from '@/shared/api/useChange'
import { safeFileName } from './safeFileName'
import { saveFile } from './saveFile'

/** A plain link cannot send the token, so the page reads the file and then saves it. Leaving the screen cancels it. */
export function useDownload() {
  const { t } = useI18n()
  const screen = new AbortController()
  onScopeDispose(() => screen.abort())

  /** The id of the file that is on its way. */
  const downloadingId = ref<string>()

  const { run, error, secondsLeft } = useChange({
    name: 'download-file',
    send: async ({ id = '', originalName }: FileRecordAdminDto) => {
      downloadingId.value = id
      try {
        const content = await downloadFile(id, { signal: screen.signal })
        const name = (content instanceof File && content.name) || originalName
        saveFile(content, safeFileName(name, t('files.nameless')))
      } finally {
        downloadingId.value = undefined
      }
    },
  })

  return { download: run, downloadingId, error, secondsLeft }
}
