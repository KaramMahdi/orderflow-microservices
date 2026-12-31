import { useI18n } from 'vue-i18n'

const MINUTES_LENGTH = 'yyyy-MM-ddTHH:mm'.length

/** Amounts and times, written the way of the language. */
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

  return { formatMoney, formatServerTime }
}
