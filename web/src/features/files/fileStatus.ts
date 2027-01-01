import { FileStatus } from '@/shared/api/generated/api.schemas'

/** The type makes the build fail when the API gets a status that is missing here. */
const STATUS_KEYS: Record<FileStatus, string> = {
  [FileStatus.Pending]: 'files.status.pending',
  [FileStatus.Active]: 'files.status.active',
  [FileStatus.Failed]: 'files.status.failed',
  [FileStatus.Rejected]: 'files.status.rejected',
}

/** Only a help for the eye: the text says it too. */
const STATUS_COLORS: Partial<Record<FileStatus, string>> = {
  [FileStatus.Active]: 'success',
  [FileStatus.Failed]: 'warning',
  [FileStatus.Rejected]: 'error',
}

export function statusColor(status: FileStatus | undefined) {
  return status && STATUS_COLORS[status]
}

/** The API can be newer than the page that is open: it then sends a status that this page does not know. */
export function statusKey(status: FileStatus | undefined) {
  return (status && STATUS_KEYS[status]) ?? 'files.status.unknown'
}
