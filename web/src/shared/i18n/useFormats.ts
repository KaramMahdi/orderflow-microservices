import { useI18n } from 'vue-i18n'

const MINUTES_LENGTH = 'yyyy-MM-ddTHH:mm'.length
// The API counts like this: its 5 MB are 5 times 1024 times 1024 bytes.
const KILOBYTE = 1024
const MEGABYTE = KILOBYTE * KILOBYTE

/** Amounts, times and sizes, written the way of the language. */
export function useFormats() {
  const { n, d } = useI18n()

  function formatMoney(amount: number, currency: string) {
    return n(amount, { style: 'currency', currency, currencyDisplay: 'code' })
  }

  /**
   * A time of the API is the one on the clock of the server, and it is shown like that (ADR-0004, ADR-0040). A browser would
   * move it to its own zone: so the zone of the server is cut off, and what is left is read and written as the same one.
   */
  function formatServerTime(time: string) {
    return d(new Date(`${time.slice(0, MINUTES_LENGTH)}Z`), {
      dateStyle: 'medium',
      timeStyle: 'short',
      timeZone: 'UTC',
    })
  }

  function formatFileSize(bytes: number) {
    const [value, unit] =
      bytes < MEGABYTE ? [bytes / KILOBYTE, 'kilobyte'] : [bytes / MEGABYTE, 'megabyte']
    return n(value, { style: 'unit', unit, maximumFractionDigits: 1 })
  }

  return { formatMoney, formatServerTime, formatFileSize }
}
