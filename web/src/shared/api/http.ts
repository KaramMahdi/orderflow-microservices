import { config } from '../config'
import { ApiError } from './ApiError'
import { readConnection } from './connection'
import { ErrorCode, isErrorCode } from './errorCode'
import { readFileName } from './fileName'

interface RequestOptions extends RequestInit {
  /** Gets the part of the upload that is already sent, from 0 to 1. */
  onUploadProgress?: (share: number) => void
}

interface Upload {
  method: string
  headers: Headers
  body: FormData
  signal: AbortSignal
  onUploadProgress: (share: number) => void
}

/**
 * The one HTTP layer (ADR-0036). Every generated operation calls it, and nothing else calls `fetch`. It returns the data of
 * the answer, a `File` for a download, or throws an `ApiError`. A request that its caller cancelled throws the reason of the caller
 * instead.
 */
export async function sendRequest<T>(
  path: string,
  { onUploadProgress, ...options }: RequestOptions = {},
): Promise<T> {
  const { readLanguage, readAccessToken, onUnauthorized } = readConnection()
  const headers = new Headers(options.headers)
  headers.set('Accept-Language', readLanguage())
  const token = await withoutNetworkErrors(options.signal, readAccessToken)
  if (token) {
    headers.set('Authorization', `Bearer ${token}`)
  }

  const url = new URL(path, config.api.origin)
  const { method = 'GET', body } = options
  const signal = limitTime(options)
  const response = await withoutNetworkErrors(options.signal, () =>
    onUploadProgress && body instanceof FormData
      ? sendUpload(url, { method, headers, body, signal, onUploadProgress })
      : fetch(url, { ...options, headers, signal }),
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

/** `fetch` does not tell how much of an upload is sent, only the older way does. The answer looks the same afterwards. */
function sendUpload(url: URL, { method, headers, body, signal, onUploadProgress }: Upload) {
  return new Promise<Response>((resolve, reject) => {
    signal.throwIfAborted()
    const request = new XMLHttpRequest()
    request.open(method, url)
    headers.forEach((value, name) => request.setRequestHeader(name, value))
    request.upload.onprogress = ({ loaded, total }) => onUploadProgress(loaded / total)
    request.onload = () =>
      resolve(
        new Response(request.responseText || null, {
          status: request.status,
          headers: readHeaders(request.getAllResponseHeaders()),
        }),
      )
    request.onerror = () => reject(new TypeError('The upload got no answer.'))
    request.onabort = () => reject(signal.reason)
    signal.addEventListener('abort', () => request.abort(), { once: true })
    request.send(body)
  })
}

function readHeaders(lines: string) {
  return new Headers(
    Array.from(lines.matchAll(/^([^:\r\n]+): *(.*?)\r?$/gm), ([, name = '', value = '']) => [
      name,
      value,
    ]),
  )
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
  return isJson(response) ? response.json() : readFile(response)
}

async function readFile(response: Response) {
  const content = await response.blob()
  const name = readFileName(response.headers.get('Content-Disposition'))
  return new File([content], name, { type: content.type })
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
