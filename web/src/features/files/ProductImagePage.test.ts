import { fireEvent, screen } from '@testing-library/vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { failed, mockApi, ok, type Answer, type Replies } from '../../../test/mockApi'
import { renderPage } from '../../../test/renderPage'
import { config } from '@/shared/config'
import ProductImagePage from './ProductImagePage.vue'

const ADDRESS = '/?product=p-1'
const PRODUCT = 'GET /api/products/p-1'
const UPLOAD = 'POST /api/files'
const SET_IMAGE = 'PUT /api/products/p-1/image'
const LIST = 'GET /api/files'
const DOWNLOAD = 'GET /api/files/f-1/content'

const [PENDING, ACTIVE, FAILED, REJECTED] = [1, 2, 3, 4]

const product = (imageFileId: string | null = null) =>
  ok({ id: 'p-1', sku: 'C-1', name: 'قهوة Arabica', imageFileId, prices: [] })
const file = (status: number, changes = {}) => ({
  id: 'f-1',
  originalName: 'photo.png',
  contentType: 'image/png',
  sizeBytes: 1_536,
  status,
  creationTime: '2026-12-31T17:47:00',
  ...changes,
})
const files = (...items: object[]) => ok({ items, totalCount: items.length })
const photo = (type = 'image/png', size = 3) =>
  new File([new Uint8Array(size)], 'photo.png', { type })

let replies: Replies
let api: ReturnType<typeof mockApi>

beforeEach(() => {
  vi.useFakeTimers({ shouldAdvanceTime: true })
  replies = {
    [PRODUCT]: () => product(),
    [LIST]: () => files(),
    [UPLOAD]: () => ({ status: 201, body: { id: 'f-1', originalName: 'photo.png' } }),
    [SET_IMAGE]: () => ok({ id: 'p-1', imageFileId: 'f-1' }),
  }
  api = mockApi(replies)
})

afterEach(() => {
  vi.restoreAllMocks()
  vi.useRealTimers()
})

async function choose(chosen: File) {
  const field = await screen.findByLabelText('New picture')
  await fireEvent.change(field, { target: { files: [chosen] } })
}

const uploadButton = () => screen.findByRole<HTMLButtonElement>('button', { name: 'Upload' })

async function upload(chosen = photo()) {
  await choose(chosen)
  await fireEvent.click(await uploadButton())
}

describe('the product', () => {
  it('is chosen with a search, and stays in the address', async () => {
    replies['GET /api/products/search'] = () =>
      ok({ items: [{ id: 'p-1', sku: 'C-1', name: 'قهوة Arabica', prices: [] }], totalCount: 1 })
    const { router } = await renderPage(ProductImagePage, '/')
    expect(screen.queryByLabelText('New picture')).toBeNull()

    const search = screen.getByRole('combobox', { name: 'Choose a product' })
    await fireEvent.focus(search)
    await fireEvent.update(search, 'قهوة')
    await fireEvent.click(await screen.findByRole('option', { name: /قهوة Arabica/ }))

    expect(await screen.findByRole('heading', { name: 'قهوة Arabica' })).toBeTruthy()
    expect(router.currentRoute.value.query).toEqual({ product: 'p-1' })
  })

  it('that does not exist has no form, only the message of the API', async () => {
    replies[PRODUCT] = () => failed(404, 'The product was not found.')
    await renderPage(ProductImagePage, ADDRESS)

    expect(await screen.findByText('The product was not found.')).toBeTruthy()
    expect(screen.queryByLabelText('New picture')).toBeNull()
  })
})

describe('an upload', () => {
  it('shows how much is sent, then the check, and becomes the picture of the product', async () => {
    let answer: ((late: Answer) => void) | undefined
    replies[UPLOAD] = () => new Promise((resolve) => (answer = resolve))
    await renderPage(ProductImagePage, ADDRESS)
    await upload()

    await vi.waitFor(() => expect(answer).toBeTruthy())
    api.progress(1, 4)
    expect(await screen.findByText('Sent: 25%')).toBeTruthy()
    const bar = screen.getByRole('progressbar', { name: 'Upload' })
    expect(bar.getAttribute('aria-valuenow')).toBe('25')
    api.progress(4, 4)
    expect(await screen.findByText('The file is being checked for viruses.')).toBeTruthy()

    replies[PRODUCT] = () => product('f-1')
    replies[LIST] = () => files(file(ACTIVE))
    answer?.({ status: 201, body: { id: 'f-1' } })

    expect(await screen.findByText('The product has its new picture.')).toBeTruthy()
    expect(screen.queryByRole('progressbar', { name: 'Upload' })).toBeNull()
    expect(api.sent(UPLOAD)).toMatchObject([
      {
        ModuleName: 'Catalog',
        EntityName: 'Product',
        EntityId: 'p-1',
        File: { name: 'photo.png' },
      },
    ])
    expect(api.sent(SET_IMAGE)).toEqual([{ fileId: 'f-1' }])
    expect(await screen.findByRole('cell', { name: 'photo.png' })).toBeTruthy()
    await vi.waitFor(() => expect(api.asked(PRODUCT)).toHaveLength(2))
  })

  it.each([
    [photo('application/pdf'), 'Choose a PNG, JPEG or GIF picture.'],
    [
      photo('image/png', config.upload.maxBytes + 1),
      'This file is too large. The maximum is 5 MB.',
    ],
  ])('is not sent when the browser already sees the problem', async (chosen, message) => {
    await renderPage(ProductImagePage, ADDRESS)
    await choose(chosen)

    expect(await screen.findByText(message)).toBeTruthy()
    expect((await uploadButton()).disabled).toBe(true)

    await choose(photo('image/gif', config.upload.maxBytes))
    await vi.waitFor(async () => expect((await uploadButton()).disabled).toBe(false))
    expect(screen.queryByText(message)).toBeNull()
  })

  it.each([
    [422, 'The file is too large. The maximum is 5242880 bytes.'],
    [422, "Files of the type 'image/png' are not allowed."],
    [422, 'The file was rejected because malware was found in it.'],
    [403, 'You may not do this.'],
    [422, "The content of the file is not of the type 'image/png'."],
    [404, 'The record that the file should belong to was not found.'],
    [409, 'The file f-1 was already processed.'],
    [500, 'Something went wrong.'],
    [503, 'The virus scan does not answer.'],
  ])('that is refused with %d shows why: %s', async (code, message) => {
    await renderPage(ProductImagePage, ADDRESS)
    replies[UPLOAD] = () => failed(code, message)
    replies[LIST] = () => files(file(REJECTED))
    await upload()

    expect(await screen.findByText(message)).toBeTruthy()
    expect(api.sent(SET_IMAGE)).toEqual([])
    // A refused file has a record too.
    expect(await screen.findByText('Rejected')).toBeTruthy()
    expect((await uploadButton()).disabled).toBe(false)
  })

  it('that gets no answer says so, and can be sent again', async () => {
    replies[UPLOAD] = () => Promise.reject(new TypeError('Failed to fetch'))
    await renderPage(ProductImagePage, ADDRESS)
    await upload()
    expect(await screen.findByText(/^The server did not answer/)).toBeTruthy()

    replies[UPLOAD] = () => ({ status: 201, body: { id: 'f-1' } })
    await fireEvent.click(await uploadButton())

    expect(await screen.findByText('The product has its new picture.')).toBeTruthy()
    expect(api.sent(UPLOAD)).toHaveLength(2)
  })

  it('is not sent twice when only the last step failed', async () => {
    replies[SET_IMAGE] = () => failed(503, 'Not now.')
    await renderPage(ProductImagePage, ADDRESS)
    await upload()
    expect(await screen.findByText('Not now.')).toBeTruthy()
    expect(screen.getByText(/^The file is uploaded, but/)).toBeTruthy()

    replies[SET_IMAGE] = () => ok({ id: 'p-1', imageFileId: 'f-1' })
    await fireEvent.click(await uploadButton())

    expect(await screen.findByText('The product has its new picture.')).toBeTruthy()
    expect([api.sent(UPLOAD).length, api.sent(SET_IMAGE).length]).toEqual([1, 2])
  })

  it('is sent again for another file after the last step failed', async () => {
    replies[SET_IMAGE] = () => failed(503, 'Not now.')
    await renderPage(ProductImagePage, ADDRESS)
    await upload()
    await screen.findByText('Not now.')

    await upload(photo('image/gif'))

    await vi.waitFor(() => expect(api.sent(UPLOAD)).toHaveLength(2))
  })

  it('starts at zero again after another upload', async () => {
    replies[UPLOAD] = () => {
      api.progress(4, 4)
      return failed(503, 'Not now.')
    }
    await renderPage(ProductImagePage, ADDRESS)
    await upload()
    await screen.findByText('Not now.')

    const shown: string[] = []
    const observer = new MutationObserver(() => shown.push(document.body.textContent))
    observer.observe(document.body, { subtree: true, childList: true, characterData: true })
    replies[UPLOAD] = () => new Promise(() => {})
    await fireEvent.click(await uploadButton())
    expect(await screen.findByText('Sent: 0%')).toBeTruthy()
    observer.disconnect()

    expect(shown.filter((text) => text.includes('being checked'))).toEqual([])
  })

  it('is sent once for a double click, and no other product can be chosen meanwhile', async () => {
    replies[UPLOAD] = () => new Promise(() => {})
    await renderPage(ProductImagePage, ADDRESS)
    await choose(photo())
    const button = await uploadButton()

    fireEvent.click(button)
    fireEvent.click(button)

    await vi.waitFor(() => expect(api.sent(UPLOAD)).toHaveLength(1))
    const search = screen.getByRole<HTMLInputElement>('combobox', { name: 'Choose a product' })
    await vi.waitFor(() => expect(search.disabled).toBe(true))
    expect(api.sent(UPLOAD)).toHaveLength(1)
  })

  it('waits after too many uploads', async () => {
    replies[UPLOAD] = () => failed(429, 'Too many uploads.', { 'Retry-After': '2' })
    await renderPage(ProductImagePage, ADDRESS)
    await upload()

    expect(await screen.findByText('Too many uploads.')).toBeTruthy()
    expect(screen.getByRole('timer').textContent).toContain('2')
    expect((await uploadButton()).disabled).toBe(true)

    await vi.advanceTimersByTimeAsync(2_000)
    expect((await uploadButton()).disabled).toBe(false)
  })
})

describe('the files', () => {
  it('have their status in words, and only a ready one can be downloaded', async () => {
    replies[LIST] = () =>
      files(
        ...[PENDING, ACTIVE, REJECTED, FAILED, 99].map((status) =>
          file(status, { id: `f-${status}`, originalName: `${status}.png` }),
        ),
      )
    const { i18n } = await renderPage(ProductImagePage, ADDRESS)
    const textOf = async (status: number) =>
      (await screen.findByRole('row', { name: new RegExp(`^${status}\\.png`) })).textContent

    expect(await textOf(PENDING)).toContain('Being checked')
    expect(screen.getByRole('columnheader', { name: 'Date (server time)' })).toBeTruthy()
    expect(await textOf(ACTIVE)).toContain('Ready')
    expect(await textOf(REJECTED)).toContain('Rejected')
    expect(await textOf(FAILED)).toContain('The check did not finish')
    expect(await textOf(99)).toContain('Unknown')
    expect(screen.getAllByRole('button', { name: /^Download/ })).toHaveLength(1)
    expect(await textOf(ACTIVE)).toContain('1.5 kB')

    i18n.global.locale.value = 'ar'
    expect(await screen.findByText('قيد الفحص')).toBeTruthy()
    expect(screen.getByText('جاهز')).toBeTruthy()
    expect(screen.getByText('مرفوض')).toBeTruthy()
  })

  it('are read again while one is being checked, and no longer afterwards', async () => {
    replies[LIST] = () => files(file(PENDING))
    await renderPage(ProductImagePage, ADDRESS)
    await screen.findByText('Being checked')

    replies[LIST] = () => files(file(ACTIVE))
    await vi.advanceTimersByTimeAsync(config.polling.statusMs)
    expect(await screen.findByText('Ready')).toBeTruthy()

    const { length } = api.asked(LIST)
    await vi.advanceTimersByTimeAsync(5 * config.polling.statusMs)
    expect(api.asked(LIST)).toHaveLength(length)
  })

  it('can also be rejected while the page waits, and an error that can pass does not end the waiting', async () => {
    replies[LIST] = () => files(file(PENDING))
    await renderPage(ProductImagePage, ADDRESS)
    await screen.findByText('Being checked')

    replies[LIST] = () => failed(503, 'Not now.')
    // The first read, and the two that follow a failed one.
    await vi.advanceTimersByTimeAsync(config.polling.statusMs + 5_000)
    expect(await screen.findByText('Not now.')).toBeTruthy()
    expect(screen.getByText('Being checked')).toBeTruthy()

    replies[LIST] = () => files(file(REJECTED))
    await vi.advanceTimersByTimeAsync(config.polling.statusMs)
    expect(await screen.findByText('Rejected')).toBeTruthy()
    expect(screen.queryByText('Not now.')).toBeNull()
  })

  it('are not asked for again after a refusal', async () => {
    replies[LIST] = () => files(file(PENDING))
    await renderPage(ProductImagePage, ADDRESS)
    await screen.findByText('Being checked')

    replies[LIST] = () => failed(403, 'You may not see the files.')
    await vi.advanceTimersByTimeAsync(config.polling.statusMs)
    expect(await screen.findByText('You may not see the files.')).toBeTruthy()

    const { length } = api.asked(LIST)
    await vi.advanceTimersByTimeAsync(5 * config.polling.statusMs)
    expect(api.asked(LIST)).toHaveLength(length)
  })

  it('are those of the product, page by page', async () => {
    replies[LIST] = () => ok({ items: [file(ACTIVE)], totalCount: 11 })
    await renderPage(ProductImagePage, ADDRESS)
    await screen.findByText('Ready')
    expect(api.asked(LIST)).toEqual([
      {
        ModuleName: 'Catalog',
        EntityName: 'Product',
        EntityId: 'p-1',
        PageNumber: '1',
        PageSize: '10',
      },
    ])

    await fireEvent.click(screen.getByRole('button', { name: 'Go to page 2' }))
    await vi.waitFor(() => expect(api.asked(LIST).at(-1)?.PageNumber).toBe('2'))
  })

  it('can be none', async () => {
    await renderPage(ProductImagePage, ADDRESS)

    expect(await screen.findByText('This product has no files yet.')).toBeTruthy()
  })
})

describe('the name of a file', () => {
  const NAMES = [
    ['صورة القهوة (١).png', 'صورة القهوة (١).png'],
    ['قهوة Arabica 250g.png', 'قهوة Arabica 250g.png'],
    ['../../../../outside.png', 'outside.png'],
    ['C:\\Windows\\hosts', 'hosts'],
    ['<img src=x onerror=alert(1)>.png', '_img src=x onerror=alert(1)_.png'],
    ['"><iframe srcdoc=x>', '___iframe srcdoc=x_'],
    ['photo\u202Egnp.exe', 'photognp.exe'],
  ] as const

  it.each(['en', 'ar'] as const)('is only a text on the page in "%s"', async (language) => {
    replies[LIST] = () =>
      files(
        ...NAMES.map(([originalName], index) => file(ACTIVE, { id: `f-${index}`, originalName })),
      )
    const { i18n } = await renderPage(ProductImagePage, ADDRESS)
    i18n.global.locale.value = language

    const { t } = i18n.global
    for (const [, shown] of NAMES) {
      const name = await screen.findByText(shown)
      // Its own direction, whatever the language of the page is.
      expect(name.tagName).toBe('BDI')
      expect(
        screen.getByRole('button', { name: t('files.downloadName', { name: shown }) }),
      ).toBeTruthy()
    }
    expect(document.querySelector('td img, iframe, [onerror]')).toBeNull()
  })

  it('is shown the same way when the user has just chosen the file', async () => {
    await renderPage(ProductImagePage, ADDRESS)
    await choose(new File(['x'], '../<b onclick=x>صورة (١).png', { type: 'image/png' }))

    const name = await screen.findByText('_b onclick=x_صورة (١).png')
    expect(name.tagName).toBe('BDI')
    expect(document.querySelector('[onclick]')).toBeNull()
  })

  it('is only a text in a message of the API', async () => {
    const message = "Files of the type '<img src=x onerror=alert(1)>' are not allowed."
    replies[UPLOAD] = () => failed(422, message)
    await renderPage(ProductImagePage, ADDRESS)
    await upload()

    expect(await screen.findByText(message)).toBeTruthy()
    expect(document.querySelector('[onerror]')).toBeNull()
  })
})

describe('a download', () => {
  let saved: string[]
  const createUrl = vi.fn<(content: Blob) => string>()
  const releaseUrl = vi.fn<(url: string) => void>()

  beforeEach(() => {
    saved = []
    // jsdom has neither of them, and it cannot save a file.
    createUrl.mockReset().mockReturnValue('blob:one')
    releaseUrl.mockReset()
    Object.assign(URL, { createObjectURL: createUrl, revokeObjectURL: releaseUrl })
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
      this: HTMLAnchorElement,
    ) {
      saved.push(`${this.href} ${this.download}`)
    })
    replies[LIST] = () => files(file(ACTIVE))
  })

  const download = async () =>
    fireEvent.click(await screen.findByRole('button', { name: 'Download photo.png' }))
  const content = (header?: string): Answer => ({
    status: 200,
    body: 'bytes',
    headers: { 'Content-Type': 'image/png', ...(header && { 'Content-Disposition': header }) },
  })

  it('is saved under the name of the answer, and its address is released afterwards', async () => {
    replies[DOWNLOAD] = () => content("attachment; filename=_.png; filename*=UTF-8''%D8%A8.png")
    await renderPage(ProductImagePage, ADDRESS)
    await download()

    await vi.waitFor(() => expect(saved).toEqual(['blob:one ب.png']))
    expect(createUrl.mock.lastCall?.[0]).toMatchObject({ size: 5, type: 'image/png' })
    expect(releaseUrl).not.toHaveBeenCalled()

    await vi.advanceTimersByTimeAsync(config.download.releaseAfterMs)
    expect(releaseUrl.mock.calls).toEqual([['blob:one']])
  })

  it.each([
    ['..%2F..%2F..%2Foutside.png', 'outside.png'],
    ['C%3A%5CWindows%5Chosts', 'hosts'],
    ['%3Cimg%20src%3Dx%20onerror%3Dalert(1)%3E.png', '_img src=x onerror=alert(1)_.png'],
    ['photo%E2%80%AEgnp.exe', 'photognp.exe'],
    ['..%2F', 'file'],
    ['%D8%B5%D9%88%D8%B1%D8%A9%20%28%D9%A1%29.png', 'صورة (١).png'],
  ])('is never saved under a path, whatever the header says: %s', async (encoded, name) => {
    replies[DOWNLOAD] = () => content(`attachment; filename=_.png; filename*=UTF-8''${encoded}`)
    await renderPage(ProductImagePage, ADDRESS)
    await download()

    await vi.waitFor(() => expect(saved).toEqual([`blob:one ${name}`]))
  })

  it('releases its address also after the user has left', async () => {
    replies[DOWNLOAD] = () => content()
    const { router } = await renderPage(ProductImagePage, ADDRESS)
    await download()
    await vi.waitFor(() => expect(saved).toHaveLength(1))

    await router.push('/other')
    await vi.advanceTimersByTimeAsync(config.download.releaseAfterMs)

    expect(releaseUrl.mock.calls).toEqual([['blob:one']])
  })

  it('has the name of the list when the answer has none', async () => {
    replies[DOWNLOAD] = () => content()
    await renderPage(ProductImagePage, ADDRESS)
    await download()

    await vi.waitFor(() => expect(saved).toEqual(['blob:one photo.png']))
  })

  it.each([
    [403, 'You are not allowed to open this file.'],
    [404, 'The file f-1 was not found.'],
  ])('that is refused with %d shows why, and saves nothing', async (code, message) => {
    replies[DOWNLOAD] = () => failed(code, message)
    await renderPage(ProductImagePage, ADDRESS)
    await download()

    expect(await screen.findByText(message)).toBeTruthy()
    expect(saved).toEqual([])
    expect(createUrl).not.toHaveBeenCalled()
  })

  it('is cancelled when the user leaves the screen', async () => {
    let answer: ((late: Answer) => void) | undefined
    replies[DOWNLOAD] = () => new Promise((resolve) => (answer = resolve))
    const { router } = await renderPage(ProductImagePage, ADDRESS)
    await download()
    await vi.waitFor(() => expect(answer).toBeTruthy())

    await router.push('/other')
    await screen.findByText('another page')
    expect(api.isLastCancelled()).toBe(true)
    answer?.(content())
    await vi.advanceTimersByTimeAsync(100)

    expect(saved).toEqual([])
  })
})
