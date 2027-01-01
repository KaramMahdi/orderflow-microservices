import { watchEffect } from 'vue'
import { useI18n } from 'vue-i18n'
import { createVuetify } from 'vuetify'
import { mdi } from 'vuetify/iconsets/mdi-svg'
import { createVueI18nAdapter } from 'vuetify/locale/adapters/vue-i18n'
import type { createOrderFlowI18n } from '@/shared/i18n'
import { readStoredTheme } from './themeStorage'
import { icons } from './icons'
import { themes } from './themes'
import 'vuetify/styles'
import '@fontsource-variable/readex-pro/index.css'
import './look.css'

type AdapterI18n = Parameters<typeof createVueI18nAdapter>[0]['i18n']

/** The kit in the look of the website. Vuetify knows that Arabic is written from right to left, and turns with the language. */
export function createOrderFlowVuetify(i18n: ReturnType<typeof createOrderFlowI18n>) {
  // The type of the adapter accepts any language as text, and ours is only "en" or "ar". While the page runs it is the same.
  const adapterI18n = i18n as unknown as AdapterI18n

  // The Content-Security-Policy lets the colours of the kit in only with the number of this answer of nginx (ADR-0042).
  const cspNonce = document.querySelector<HTMLMetaElement>('meta[property="csp-nonce"]')?.nonce

  const vuetify = createVuetify({
    locale: { adapter: createVueI18nAdapter({ i18n: adapterI18n, useI18n }) },
    icons: { defaultSet: 'mdi', aliases: icons, sets: { mdi } },
    // One kind of field on every screen. The round corners are in look.css.
    defaults: Object.fromEntries(
      ['VAutocomplete', 'VFileInput', 'VNumberInput', 'VSelect', 'VTextField'].map((field) => [
        field,
        { variant: 'outlined' },
      ]),
    ),
    theme: {
      defaultTheme: readStoredTheme(),
      ...(cspNonce && { cspNonce }),
      themes,
    },
  })

  watchEffect(() => {
    document
      .querySelector('meta[name="theme-color"]')
      ?.setAttribute('content', String(vuetify.theme.current.value.colors.background))
  })

  return vuetify
}
