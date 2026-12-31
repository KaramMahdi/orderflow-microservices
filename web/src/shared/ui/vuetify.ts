import { useI18n } from 'vue-i18n'
import { createVuetify } from 'vuetify'
import { aliases, mdi } from 'vuetify/iconsets/mdi-svg'
import { createVueI18nAdapter } from 'vuetify/locale/adapters/vue-i18n'
import type { createOrderFlowI18n } from '@/shared/i18n'
import 'vuetify/styles'

type AdapterI18n = Parameters<typeof createVueI18nAdapter>[0]['i18n']

/** The theme of the website. Vuetify knows that Arabic is written from right to left, and turns with the language. */
export function createOrderFlowVuetify(i18n: ReturnType<typeof createOrderFlowI18n>) {
  // The type of the adapter accepts any language as text, and ours is only "en" or "ar". While the page runs it is the same.
  const adapterI18n = i18n as unknown as AdapterI18n

  // The Content-Security-Policy lets the colours of the kit in only with the number of this answer of nginx (ADR-0042).
  const cspNonce = document.querySelector<HTMLMetaElement>('meta[property="csp-nonce"]')?.nonce

  return createVuetify({
    locale: { adapter: createVueI18nAdapter({ i18n: adapterI18n, useI18n }) },
    // The icons that the components of Vuetify use. They are part of Vuetify, so no icon font is loaded.
    icons: { defaultSet: 'mdi', aliases, sets: { mdi } },
    theme: {
      defaultTheme: 'light',
      ...(cspNonce && { cspNonce }),
      themes: {
        light: {
          colors: {
            primary: '#1867C0',
            error: '#B00020',
            // Darker than those of the kit: the white text of an alert, and the text of a status on its pale ground, need 4.5 to 1.
            success: '#276B2B',
            warning: '#B54708',
          },
        },
      },
    },
  })
}
