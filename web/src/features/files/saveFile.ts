import { config } from '@/shared/config'
import { safeFileName } from './safeFileName'

/** Lets the browser save a file that is in the memory of the page, and releases the memory afterwards. */
export function saveFile(content: Blob, name: string) {
  const link = document.createElement('a')
  link.href = URL.createObjectURL(content)
  link.download = safeFileName(name)
  link.click()
  setTimeout(() => URL.revokeObjectURL(link.href), config.download.releaseAfterMs)
}
