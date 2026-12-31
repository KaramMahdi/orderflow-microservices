import { render } from '@testing-library/vue'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { createOrderFlowI18n } from '.'
import { useFormats } from './useFormats'

function mountFormats() {
  const i18n = createOrderFlowI18n()
  let formats: ReturnType<typeof useFormats> | undefined
  render(
    {
      setup() {
        formats = useFormats()
        return () => null
      },
    },
    { global: { plugins: [i18n] } },
  )
  if (!formats) {
    throw new Error('The component was not set up.')
  }
  return { ...formats, i18n }
}

afterEach(() => vi.unstubAllEnvs())

describe('the formats', () => {
  it.each([
    '2026-12-30T23:59:07.1234567',
    '2026-12-30T23:59:07+03:00',
    '2026-12-30T23:59:07-11:00',
    '2026-12-30T23:59:07Z',
  ])('show %s as the clock of the server had it', (time) => {
    expect(mountFormats().formatServerTime(time)).toMatch(/^Dec 30, 2026, 11:59\sPM$/)
  })

  it.each([
    ['Pacific/Kiritimati', -840],
    ['America/New_York', 300],
  ])('show the clock of the server also to a browser in %s', (zone, offset) => {
    vi.stubEnv('TZ', zone)
    expect(new Date('2026-12-30T23:59:07Z').getTimezoneOffset()).toBe(offset)

    expect(mountFormats().formatServerTime('2026-12-30T23:59:07')).toMatch(/^Dec 30, 2026, 11:59/)
  })

  it('show an amount with the code of its currency', () => {
    expect(mountFormats().formatMoney(1234.5, 'USD')).toMatch(/^USD\s1,234\.50$/)
  })

  it.each([
    [0, '0 kB'],
    [1_536, '1.5 kB'],
    [1_048_575, '1,024 kB'],
    [1_048_576, '1 MB'],
    [5_242_880, '5 MB'],
  ])('show %d bytes as %s', (bytes, text) => {
    expect(mountFormats().formatFileSize(bytes)).toBe(text)
  })

  it('follow the language', () => {
    const { formatServerTime, formatFileSize, formatMoney, i18n } = mountFormats()
    i18n.global.locale.value = 'ar'

    expect(formatMoney(1234.5, 'USD')).toBe(
      new Intl.NumberFormat('ar', {
        style: 'currency',
        currency: 'USD',
        currencyDisplay: 'code',
      }).format(1234.5),
    )
    expect(formatFileSize(1_536)).toMatch(/^1[.٫]5\s/)
    expect(formatServerTime('2026-12-30T23:59:07')).toMatch(/11:59\sم$/)
  })
})
