import { watchEffect } from 'vue'
import { createI18n } from 'vue-i18n'
import { ar as vuetifyAr, en as vuetifyEn } from 'vuetify/locale'
import { DEFAULT_LANGUAGE, LANGUAGE_DIRECTIONS } from './languages'
import { readStoredLanguage } from './languageStorage'
import ar from './messages/ar.json'
import en from './messages/en.json'

/** The texts of the website and of Vuetify. The page itself follows the language, for screen readers and the direction. */
export function createOrderFlowI18n() {
  const i18n = createI18n({
    legacy: false,
    locale: readStoredLanguage(),
    fallbackLocale: DEFAULT_LANGUAGE,
    messages: {
      en: { ...en, $vuetify: vuetifyEn },
      ar: { ...ar, $vuetify: vuetifyAr },
    },
  })

  watchEffect(() => {
    const language = i18n.global.locale.value
    document.documentElement.lang = language
    document.documentElement.dir = LANGUAGE_DIRECTIONS[language]
    document.title = i18n.global.t('app.name')
  })

  return i18n
}
