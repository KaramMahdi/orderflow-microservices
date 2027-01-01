import { readonly } from 'vue'
import { useI18n } from 'vue-i18n'
import type { Language } from './languages'
import { storeLanguage } from './languageStorage'

/** The language that the user sees. vue-i18n holds it, so there is no second copy in a store. */
export function useLanguage() {
  const { locale } = useI18n<[], Language>({ useScope: 'global' })

  function changeLanguage(language: Language) {
    locale.value = language
    storeLanguage(language)
  }

  return { language: readonly(locale), changeLanguage }
}
