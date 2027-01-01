import { config } from '@/shared/config'
import { DEFAULT_LANGUAGE, isLanguage, type Language } from './languages'

// A browser that blocks the storage throws at every access. The website then works without a remembered language.

export function readStoredLanguage(): Language {
  try {
    const stored = localStorage.getItem(config.languageStorageKey)
    return isLanguage(stored) ? stored : DEFAULT_LANGUAGE
  } catch {
    return DEFAULT_LANGUAGE
  }
}

export function storeLanguage(language: Language): void {
  try {
    localStorage.setItem(config.languageStorageKey, language)
  } catch {
    // The choice holds until the page is closed.
  }
}
