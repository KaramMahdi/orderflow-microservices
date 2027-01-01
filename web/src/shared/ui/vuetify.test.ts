import { afterEach, describe, expect, it } from 'vitest'
import { createApp } from 'vue'
import { createOrderFlowI18n } from '@/shared/i18n'
import { createOrderFlowVuetify } from './vuetify'

/** The colours of the kit, which it writes into the page while the website starts. */
function writtenColours() {
  const i18n = createOrderFlowI18n()
  createApp({}).use(i18n).use(createOrderFlowVuetify(i18n))
  return document.getElementById('vuetify-theme-stylesheet')
}

afterEach(() => {
  document.head.innerHTML = ''
})

// The Content-Security-Policy of nginx lets only this number in (ADR-0042).
describe('the colours of the kit', () => {
  it('have the number that nginx wrote into the page', () => {
    document.head.innerHTML = '<meta property="csp-nonce" nonce="number-of-this-answer">'

    expect(writtenColours()?.nonce).toBe('number-of-this-answer')
  })

  it('are written without a number when the page has none', () => {
    expect(writtenColours()?.textContent).toContain('--v-theme-primary')
  })
})
