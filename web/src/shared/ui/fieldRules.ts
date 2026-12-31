import { useI18n } from 'vue-i18n'

const TWO_LETTERS = /^[a-z]{2}$/i

export function isCountryCode(text: string) {
  return TWO_LETTERS.test(text)
}

/** Only so that the user need not wait for the answer. The API checks everything again, and more. */
export function useFieldRules() {
  const { t } = useI18n()

  return {
    required: (value: string | number | null) =>
      String(value ?? '').trim() !== '' || t('fields.required'),
    countryCode: (value: string | null) =>
      isCountryCode(value?.trim() ?? '') || t('fields.countryCodeWrong'),
  }
}
