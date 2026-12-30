import type { ErrorCode } from './errorCode'

interface ApiErrorDetails {
  code?: ErrorCode | undefined
  message?: string | undefined
  correlationId?: string | undefined
  retryAfterSeconds?: number | undefined
  cause?: unknown
}

/** A request that failed. It never holds the request itself, because that has the token (ADR-0034). */
export class ApiError extends Error {
  override readonly name = 'ApiError'

  /** Undefined when no answer came, or one that is not from the API. */
  readonly code: ErrorCode | undefined

  /** The id under which the log of the API has this request. */
  readonly correlationId: string | undefined

  /** How long to wait before the next try, after too many requests. */
  readonly retryAfterSeconds: number | undefined

  /** The message is the one of the API, in the language of the user, or empty. */
  constructor({ code, message, correlationId, retryAfterSeconds, cause }: ApiErrorDetails) {
    super(message, { cause })
    this.code = code
    this.correlationId = correlationId
    this.retryAfterSeconds = retryAfterSeconds
  }
}
