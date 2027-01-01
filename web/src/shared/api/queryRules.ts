import type { QueryClientConfig } from '@tanstack/vue-query'
import { config } from '../config'
import { ApiError } from './ApiError'
import { ErrorCode } from './errorCode'

/** The lists of products in the cache. An order and a new picture change them, and those are other features. */
export const PRODUCTS_KEY = 'products'

/** What can be better a moment later: no answer, and an error of the server. A 429 waits for the user. */
export function isTemporary(error: Error) {
  return (
    error instanceof ApiError &&
    (error.code === undefined || error.code >= ErrorCode.InternalServerError)
  )
}

export function shouldRetryRead(failureCount: number, error: Error) {
  return isTemporary(error) && failureCount < config.reading.maxRetries
}

/**
 * The rules for reading (ADR-0043). A change, such as an order or a payment, is never sent again by itself. Without "always", the
 * library would keep it while the browser is offline, and send it later, when the user has long given up.
 */
export const queryClientConfig: QueryClientConfig = {
  defaultOptions: {
    queries: { retry: shouldRetryRead, staleTime: config.reading.staleTimeMs },
    mutations: { retry: false, networkMode: 'always' },
  },
}
