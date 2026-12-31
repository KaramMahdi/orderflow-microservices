import { keepPreviousData, useQuery, useQueryClient } from '@tanstack/vue-query'
import { useLanguage } from '../i18n/useLanguage'
import { ApiError } from './ApiError'
import { ErrorCode } from './errorCode'
import { getMyCustomer } from './generated/api'
import type { CustomerDto } from './generated/api.schemas'

const KEY = 'my-customer'

/** The customer of the signed-in user. Null, not an error: the user has an account, but has not given the details yet. */
export function useMyCustomer() {
  const { language } = useLanguage()
  const queryClient = useQueryClient()

  const { data, error, refetch } = useQuery({
    queryKey: [KEY, language],
    queryFn: async ({ signal }): Promise<CustomerDto | null> => {
      try {
        return await getMyCustomer({ signal })
      } catch (failure) {
        if (failure instanceof ApiError && failure.code === ErrorCode.NotFound) {
          return null
        }
        throw failure
      }
    },
    placeholderData: keepPreviousData,
  })

  /** After a change, the answer of the API is the new state. */
  function setCustomer(customer: CustomerDto) {
    queryClient.setQueriesData({ queryKey: [KEY] }, customer)
  }

  return { customer: data, error, refetch, setCustomer }
}
