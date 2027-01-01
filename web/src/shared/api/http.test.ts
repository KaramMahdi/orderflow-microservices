import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { fakeUploads } from '../../../test/fakeUploads'
import { config } from '@/shared/config'
import { createOrderFlowI18n } from '@/shared/i18n'
import { ApiError } from './ApiError'
import { connectApi } from './connection'
import { ErrorCode } from './errorCode'
import { errorText } from './errorText'
import {
  createCategory,
  disableUser,
  downloadFile,
  getProduct,
  searchProducts,
  uploadFile,
} from './generated/api'

const fetchMock = vi.fn<typeof fetch>()
const onUnauthorized = vi.fn<() => Promise<void>>()
const readAccessToken = vi.fn<() => Promise<string | undefined>>()
let language = 'en'

function json(body: unknown, status = 200, headers: Record<string, string> = {}) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json; charset=utf-8', ...headers },
  })
}

/** The request that the browser would have sent. */
function sentRequest() {
  const [url, options] = fetchMock.mock.lastCall ?? []
  return { url: String(url), body: options?.body, headers: new Headers(options?.headers) }
}

async function errorOf(request: Promise<unknown>): Promise<ApiError> {
  const error = await request.then(
    () => undefined,
    (reason: unknown) => reason,
  )
  expect(error).toBeInstanceOf(ApiError)
  return error as ApiError
}

beforeEach(() => {
  vi.stubGlobal('fetch', fetchMock)
  language = 'en'
  connectApi({ readLanguage: () => language, readAccessToken, onUnauthorized })
})

afterEach(() => {
  vi.useRealTimers()
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
  vi.resetAllMocks()
})

describe('an id in the path of a request', () => {
  it.each([
    ['../categories', '/api/products/..%2Fcategories'],
    ['..\\categories', '/api/products/..%5Ccategories'],
    ['p-1/image', '/api/products/p-1%2Fimage'],
    ['p-1?PageSize=1000', '/api/products/p-1%3FPageSize%3D1000'],
    ['p-1#x', '/api/products/p-1%23x'],
    ['%2e%2e/categories', '/api/products/%252e%252e%2Fcategories'],
  ])('cannot lead to another address of the API: %s', async (id, path) => {
    fetchMock.mockResolvedValue(json({}))

    await getProduct(id)

    expect(sentRequest().url).toBe(`${config.api.origin}${path}`)
  })

  it('stays as it is when it is a real one', async () => {
    const id = 'f732da23-3f3f-4e7d-9881-39d6c8138a27'
    fetchMock.mockResolvedValue(json({}))

    await getProduct(id)

    expect(sentRequest().url).toBe(`${config.api.origin}/api/products/${id}`)
  })
})

describe('a request', () => {
  it('goes to the address of the API and returns the data', async () => {
    fetchMock.mockResolvedValue(json({ items: [], totalCount: 0 }))

    const page = await searchProducts({ Text: 'قهوة', PageNumber: 2 })

    expect(page).toEqual({ items: [], totalCount: 0 })
    const url = new URL(sentRequest().url)
    expect(url.origin + url.pathname).toBe('http://api.test/api/products/search')
    expect(Object.fromEntries(url.searchParams)).toEqual({ Text: 'قهوة', PageNumber: '2' })
  })

  it('carries the token only while there is one', async () => {
    fetchMock.mockImplementation(async () => json({}))

    await getProduct('1')
    expect(sentRequest().headers.has('Authorization')).toBe(false)

    readAccessToken.mockResolvedValue('a-token')
    await getProduct('1')
    expect(sentRequest().headers.get('Authorization')).toBe('Bearer a-token')
  })

  it('asks for the language that the user sees now', async () => {
    fetchMock.mockImplementation(async () => json({}))

    await getProduct('1')
    expect(sentRequest().headers.get('Accept-Language')).toBe('en')

    language = 'ar'
    await getProduct('1')
    expect(sentRequest().headers.get('Accept-Language')).toBe('ar')
  })

  it('sends JSON as JSON, and leaves the type of a form to the browser', async () => {
    fetchMock.mockImplementation(async () => json({}))

    await createCategory({ name: 'Coffee' })
    expect(sentRequest().headers.get('Content-Type')).toBe('application/json')
    expect(sentRequest().body).toBe('{"name":"Coffee"}')

    await uploadFile({ File: new Blob(['x']) })
    expect(sentRequest().headers.has('Content-Type')).toBe(false)
    expect(sentRequest().body).toBeInstanceOf(FormData)
  })

  it('carries the token for a download too: a link could not', async () => {
    readAccessToken.mockResolvedValue('a-token')
    fetchMock.mockResolvedValue(new Response('bytes'))

    await downloadFile('1')

    expect(sentRequest().url).toBe('http://api.test/api/files/1/content')
    expect(sentRequest().headers.get('Authorization')).toBe('Bearer a-token')
  })

  it('returns a file as a Blob, and nothing for an empty answer', async () => {
    fetchMock.mockResolvedValueOnce(
      new Response('bytes', { headers: { 'Content-Type': 'image/png' } }),
    )
    const file = await downloadFile('1')
    expect(file.type).toBe('image/png')
    expect(file.size).toBe(5)

    fetchMock.mockResolvedValueOnce(new Response(null, { status: 204 }))
    expect(await disableUser('1')).toBeUndefined()
  })
})

describe('the name of a file', () => {
  const nameOf = async (header?: string) => {
    fetchMock.mockResolvedValue(
      new Response('bytes', {
        headers: { 'Content-Type': 'image/png', ...(header && { 'Content-Disposition': header }) },
      }),
    )
    const file = await downloadFile('1')
    expect(file).toBeInstanceOf(File)
    return (file as File).name
  }

  it.each([
    ["attachment; filename=photo.png; filename*=UTF-8''photo.png", 'photo.png'],
    [
      'attachment; filename="____ (2).png"; filename*=UTF-8\'\'%D8%B5%D9%88%D8%B1%D8%A9%20%282%29.png',
      'صورة (2).png',
    ],
    ['attachment; filename="a; b=\\"c\\".png"', 'a; b="c".png'],
    ['attachment; filename=photo.png', 'photo.png'],
    ['attachment; filename="old.png"; filename*=UTF-8\'\'%E0%A4%A.png', 'old.png'],
  ])('comes from the header %s', async (header, name) => {
    expect(await nameOf(header)).toBe(name)
  })

  it.each([undefined, 'attachment'])('is empty when the header is %s', async (header) => {
    expect(await nameOf(header)).toBe('')
  })
})

describe('an upload that reports its progress', () => {
  const form = { File: new Blob(['x']) }
  let uploads: ReturnType<typeof fakeUploads>

  beforeEach(() => {
    uploads = fakeUploads(fetchMock)
  })

  it('sends the same request as every other one, and returns the data', async () => {
    readAccessToken.mockResolvedValue('a-token')
    language = 'ar'
    fetchMock.mockResolvedValue(json({ id: 'f-1' }, 201))

    expect(await uploadFile(form, { onUploadProgress: () => {} })).toEqual({ id: 'f-1' })

    const { url, headers, body } = sentRequest()
    expect(url).toBe('http://api.test/api/files')
    expect(headers.get('Authorization')).toBe('Bearer a-token')
    expect(headers.get('Accept-Language')).toBe('ar')
    expect(headers.has('Content-Type')).toBe(false)
    expect(body).toBeInstanceOf(FormData)
  })

  it('says which part is sent', async () => {
    const shares: number[] = []
    fetchMock.mockImplementation(async () => {
      uploads.progress(1, 4)
      uploads.progress(4, 4)
      return json({ id: 'f-1' }, 201)
    })

    await uploadFile(form, { onUploadProgress: (share) => shares.push(share) })

    expect(shares).toEqual([0.25, 1])
  })

  it('fails like every other request', async () => {
    const upload = () => errorOf(uploadFile(form, { onUploadProgress: () => {} }))

    fetchMock.mockResolvedValueOnce(
      json({ code: 429, message: 'Slow' }, 429, { 'Retry-After': '42', 'X-Correlation-ID': 'abc' }),
    )
    expect(await upload()).toMatchObject({
      code: ErrorCode.TooManyRequests,
      message: 'Slow',
      retryAfterSeconds: 42,
      correlationId: 'abc',
    })

    fetchMock.mockRejectedValueOnce(new TypeError('Failed to fetch'))
    expect(await upload()).toMatchObject({ code: undefined, message: '' })
  })

  it('stops when the screen or the time ends it', async () => {
    fetchMock.mockImplementation(() => new Promise(() => {}))

    const screen = new AbortController()
    const cancelled = uploadFile(form, { onUploadProgress: () => {}, signal: screen.signal })
    await vi.waitFor(() => expect(fetchMock).toHaveBeenCalledOnce())
    screen.abort()
    await expect(cancelled).rejects.toMatchObject({ name: 'AbortError' })
    expect(fetchMock.mock.lastCall?.[1]?.signal?.aborted).toBe(true)

    vi.spyOn(AbortSignal, 'timeout').mockReturnValue(
      AbortSignal.abort(new DOMException('Too late', 'TimeoutError')),
    )
    expect((await errorOf(uploadFile(form, { onUploadProgress: () => {} }))).code).toBeUndefined()
    expect(fetchMock).toHaveBeenCalledOnce()
  })
})

describe('an error of the API', () => {
  it('has the code, the message and the correlation id of the answer', async () => {
    fetchMock.mockResolvedValue(
      json({ code: 409, message: 'نفد المخزون' }, 409, { 'X-Correlation-ID': 'abc-1' }),
    )

    const error = await errorOf(getProduct('1'))

    expect(error.code).toBe(ErrorCode.Conflict)
    expect(error.message).toBe('نفد المخزون')
    expect(error.correlationId).toBe('abc-1')
    expect(error.retryAfterSeconds).toBeUndefined()
  })

  it.each(Object.entries(ErrorCode))('becomes an ApiError with the code %s', async (_, code) => {
    fetchMock.mockResolvedValue(json({ code, message: 'A message' }, code))

    expect(await errorOf(getProduct('1'))).toMatchObject({ code, message: 'A message' })
  })

  it('says how long to wait after too many requests', async () => {
    fetchMock.mockResolvedValue(json({ code: 429, message: 'Slow' }, 429, { 'Retry-After': '42' }))

    expect(await errorOf(getProduct('1'))).toMatchObject({
      code: ErrorCode.TooManyRequests,
      retryAfterSeconds: 42,
    })
  })

  it.each(['', 'Wed, 30 Dec 2026 10:00:00 GMT', '-1'])(
    'has no time to wait when the header is "%s"',
    async (header) => {
      fetchMock.mockResolvedValue(json({ code: 429, message: '' }, 429, { 'Retry-After': header }))

      expect((await errorOf(getProduct('1'))).retryAfterSeconds).toBeUndefined()
    },
  )

  it('leads to the sign-in when the API does not know the user, and only then', async () => {
    fetchMock.mockResolvedValueOnce(json({ code: 403, message: 'No' }, 403))
    expect((await errorOf(getProduct('1'))).code).toBe(ErrorCode.Forbidden)
    fetchMock.mockResolvedValueOnce(json({ code: 404, message: 'None' }, 404))
    expect((await errorOf(getProduct('1'))).code).toBe(ErrorCode.NotFound)
    expect(onUnauthorized).not.toHaveBeenCalled()

    fetchMock.mockResolvedValueOnce(json({ code: 401, message: 'Who?' }, 401))
    expect((await errorOf(getProduct('1'))).code).toBe(ErrorCode.Unauthorized)
    expect(onUnauthorized).toHaveBeenCalledOnce()
  })

  it('takes the code from the status when something before the API answers', async () => {
    fetchMock.mockResolvedValueOnce(new Response('<html>', { status: 503 }))
    expect(await errorOf(getProduct('1'))).toMatchObject({
      code: ErrorCode.ServiceUnavailable,
      message: '',
    })

    fetchMock.mockResolvedValueOnce(json({ code: 1, message: 5 }, 502))
    expect(await errorOf(getProduct('1'))).toMatchObject({ code: undefined, message: '' })
  })
})

describe('no answer', () => {
  it('is an ApiError without a code when the network fails', async () => {
    fetchMock.mockRejectedValue(new TypeError('Failed to fetch'))

    expect(await errorOf(getProduct('1'))).toMatchObject({ code: undefined, message: '' })
  })

  it('is an ApiError when an old token cannot be renewed, and nothing is sent', async () => {
    readAccessToken.mockRejectedValue(new TypeError('Failed to fetch'))

    expect((await errorOf(getProduct('1'))).code).toBeUndefined()
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('has a clear text in both languages, without the text of the browser', async () => {
    const { t, locale } = createOrderFlowI18n().global
    fetchMock.mockRejectedValue(new TypeError('Failed to fetch'))
    const error = await errorOf(getProduct('1'))

    expect(errorText(error, t)).toBe(
      'The server did not answer. Check your connection and try again.',
    )
    locale.value = 'ar'
    expect(errorText(error, t)).toBe('لم يصل رد من الخادم. تحقق من الاتصال ثم حاول مرة أخرى.')
  })

  it('is an ApiError when the connection breaks in the middle of the answer', async () => {
    const response = json({})
    vi.spyOn(response, 'json').mockRejectedValue(new TypeError('terminated'))
    fetchMock.mockResolvedValue(response)

    expect((await errorOf(getProduct('1'))).code).toBeUndefined()
  })

  it.each([
    ['a request', config.api.requestTimeoutMs, () => getProduct('1')],
    ['an upload', config.api.uploadTimeoutMs, () => uploadFile({ File: new Blob(['x']) })],
  ])('ends %s after its own time', async (_, timeoutMs, send) => {
    const timeout = vi
      .spyOn(AbortSignal, 'timeout')
      .mockReturnValue(AbortSignal.abort(new DOMException('Too late', 'TimeoutError')))
    fetchMock.mockImplementation(async (_url, options) => {
      options?.signal?.throwIfAborted()
      return json({})
    })

    expect((await errorOf(send())).code).toBeUndefined()
    expect(timeout).toHaveBeenCalledWith(timeoutMs)
  })

  it('is no error of the API when the screen itself cancelled the request', async () => {
    const screen = new AbortController()
    fetchMock.mockImplementation(async (_url, options) => {
      screen.abort()
      options?.signal?.throwIfAborted()
      return json({})
    })

    await expect(getProduct('1', { signal: screen.signal })).rejects.toMatchObject({
      name: 'AbortError',
    })
  })
})
