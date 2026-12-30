/** The languages of the website, with their direction (ADR-0042). The codes are those of the API. */
export const LANGUAGE_DIRECTIONS = {
  en: 'ltr',
  ar: 'rtl',
} as const

export type Language = keyof typeof LANGUAGE_DIRECTIONS

export const DEFAULT_LANGUAGE: Language = 'en'

export function isLanguage(value: string | null): value is Language {
  return value !== null && Object.hasOwn(LANGUAGE_DIRECTIONS, value)
}
