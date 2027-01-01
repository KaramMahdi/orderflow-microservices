import { keepPreviousData, useQuery } from '@tanstack/vue-query'
import { useLanguage } from '../i18n/useLanguage'
import { getCurrencies } from './generated/api'

/** The currencies that the API knows, and the one to start with (ADR-0003). */
export function useCurrencies() {
  const { language } = useLanguage()

  return useQuery({
    queryKey: ['currencies', language],
    queryFn: ({ signal }) => getCurrencies({ signal }),
    placeholderData: keepPreviousData,
  })
}
