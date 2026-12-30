import { config } from '../config'
import { ApiError } from './ApiError'
import { readConnection } from './connection'
import { ErrorCode, isErrorCode } from './errorCode'

/**
 * The one HTTP layer (ADR-0036). Every generated operation calls it, and nothing else calls `fetch`. It returns the data of
 * the answer, or throws an `ApiError`. A request that its caller cancelled throws the reason of the caller instead.
 */
export async function sendRequest<T>(path: string, options: RequestInit = {}): Promise<T> {
  const { readLanguage, readAccessToken, onUnauthorized } = readConnection()
  const headers = new Headers(options.headers)
  headers.set('Accept-Language', readLanguage())
  const token = await withoutNetworkErrors(options.signal, readAccessToken)
  if (token) {
    headers.set('Authorization', `Bearer ${token}`)
  }

  const response = await withoutNetworkErrors(options.signal, () =>
    fetch(new URL(path, config.api.origin), {
      ...options,
      headers,
      signal: limitTime(options),
    }),
  )

  if (!response.ok) {
    const error = await readError(response)
    if (error.code === ErrorCode.Unauthorized) {
      await onUnauthorized()
    }
    throw error
  }

  // The type comes from the OpenAPI document, and a test of the host keeps both the same.
  return (await withoutNetworkErrors(options.signal, () => readData(response))) as T
}

function limitTime({ body, signal }: RequestInit) {
  const { requestTimeoutMs, uploadTimeoutMs } = config.api
  const timeout = AbortSignal.timeout(body instanceof FormData ? uploadTimeoutMs : requestTimeoutMs)
  return signal ? AbortSignal.any([signal, timeout]) : timeout
}

/** No answer, a broken one and one that takes too long are the same for the user: an `ApiError` without a code. */
async function withoutNetworkErrors<T>(
  callerSignal: AbortSignal | null | undefined,
  action: () => Promise<T>,
): Promise<T> {
  try {
    return await action()
  } catch (error) {
    if (callerSignal?.aborted) {
      throw error
    }
    throw new ApiError({ cause: error })
  }
}

async function readData(response: Response): Promise<unknown> {
  if (response.status === 204) {
    return undefined
  }
  return isJson(response) ? response.json() : response.blob()
}

async function readError(response: Response): Promise<ApiError> {
  const body = await readErrorBody(response)
  return new ApiError({
    // Something in front of the API, such as a proxy, answers without an ErrorDto.
    code: [body.code, response.status].find(isErrorCode),
    message: typeof body.message === 'string' ? body.message : undefined,
    correlationId: response.headers.get('X-Correlation-ID') ?? undefined,
    retryAfterSeconds: readRetryAfter(response),
  })
}

async function readErrorBody(response: Response): Promise<{ code?: unknown; message?: unknown }> {
  try {
    return Object(await response.json())
  } catch {
    // Not JSON: the status still says what happened.
    return {}
  }
}

/** The API sends whole seconds. The other form of the header, a date, is not used. */
function readRetryAfter(response: Response) {
  const value = response.headers.get('Retry-After')
  return value && /^\d+$/.test(value) ? Number(value) : undefined
}

function isJson(response: Response) {
  return response.headers.get('Content-Type')?.startsWith('application/json') ?? false
}
