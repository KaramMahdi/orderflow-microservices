import { render } from '@testing-library/vue'
import { describe, expect, it } from 'vitest'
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

describe('the formats', () => {
  it.each([
    '2026-12-30T23:59:07.1234567',
    '2026-12-30T23:59:07+03:00',
    '2026-12-30T23:59:07-11:00',
    '2026-12-30T23:59:07Z',
  ])('show %s as the clock of the server had it', (time) => {
    expect(mountFormats().formatServerTime(time)).toMatch(/^Dec 30, 2026, 11:59\sPM$/)
  })

  it('show an amount with the code of its currency', () => {
    expect(mountFormats().formatMoney(1234.5, 'USD')).toMatch(/^USD\s1,234\.50$/)
  })

  it('follow the language', () => {
    const { formatServerTime, i18n } = mountFormats()
    i18n.global.locale.value = 'ar'

    expect(formatServerTime('2026-12-30T23:59:07')).toMatch(/11:59\sم$/)
  })
})
