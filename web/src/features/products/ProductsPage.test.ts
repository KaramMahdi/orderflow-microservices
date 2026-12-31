import { fireEvent, screen, within } from '@testing-library/vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { config } from '@/shared/config'
import { renderPage } from '../../../test/renderPage'
import ProductsPage from './ProductsPage.vue'

const DRINKS = { id: '0199a2f4-0000-7000-8000-000000000001', name: 'Drinks' }
const SWEETS = { id: '0199a2f4-0000-7000-8000-000000000002', name: 'Sweets' }

const TEA = {
  id: '1',
  sku: 'TEA-1',
  name: 'Tea',
  imageFileId: 'file-1',
  prices: [
    { amount: 3.5, currency: 'EUR', isConverted: true },
    { amount: 1234.5, currency: 'USD', isConverted: false },
  ],
  available: 7,
}
const COFFEE = { id: '2', sku: 'COF-1', name: 'قهوة', imageFileId: null, prices: [], available: 0 }

type Answer = { status: number; body: unknown }
type Reply = Answer | Promise<Answer>

const ok = (body: unknown): Answer => ({ status: 200, body })
const failed = (status: number, message: string): Answer => ({
  status,
  body: { code: status, message },
})

/** The answers of the API, by path. A test changes the ones that it is about. */
let replies: Record<string, (query: URLSearchParams) => Reply>
let fetchMock: ReturnType<typeof mockApi>

function mockApi() {
  return vi.spyOn(globalThis, 'fetch').mockImplementation(async (address) => {
    const { pathname, searchParams } = new URL(String(address))
    const reply = await (replies[pathname]?.(searchParams) ?? failed(404, `No reply: ${pathname}`))
    return new Response(JSON.stringify(reply.body), {
      status: reply.status,
      headers: { 'Content-Type': 'application/json' },
    })
  })
}

/** The questions that the page asked at a path, oldest first. */
function questionsAt(path: string) {
  return fetchMock.mock.calls
    .map(([address]) => new URL(String(address)))
    .filter(({ pathname }) => pathname === path)
    .map(({ searchParams }) => Object.fromEntries(searchParams))
}

const listQuestions = () => questionsAt('/api/products')
const searchQuestions = () => questionsAt('/api/products/search')

/** An answer whose only product tells what was asked for. */
const only = (name: string) => ok({ items: [{ ...TEA, name }], totalCount: 25 })

/** From now on, the path answers only when the test says so, in any order, and also when the page has cancelled the request. */
function holdAnswers(path: string) {
  const held: ((answer: Answer) => void)[] = []
  replies[path] = () => new Promise((resolve) => held.push(resolve))
  return {
    count: () => held.length,
    signals: () =>
      fetchMock.mock.calls
        .filter(([address]) => new URL(String(address)).pathname === path)
        .slice(-held.length)
        .map(([, options]) => options?.signal?.aborted),
    /** Sends the answer to one request, and gives the page the time to draw it. */
    async answer(request: number, answer: Answer) {
      held[request]?.(answer)
      await pause(20)
    },
  }
}

const searchField = () => screen.getByRole('textbox', { name: 'Search for a product' })
const pause = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms))
const waitForDebounce = () => pause(config.search.debounceMs + 50)
const productNames = () =>
  screen.queryAllByRole('heading', { level: 2 }).map(({ textContent }) => textContent)

async function choose(field: string, option: string) {
  await fireEvent.mouseDown(screen.getByRole('combobox', { name: field }))
  await fireEvent.click(await screen.findByRole('option', { name: option }))
}

beforeEach(() => {
  replies = {
    '/api/products/categories': () => ok({ items: [DRINKS, SWEETS], totalCount: 2 }),
    '/api/products/currencies': () => ok({ supported: ['USD', 'EUR', 'SAR'], default: 'USD' }),
    '/api/products': () => ok({ items: [TEA, COFFEE], totalCount: 25 }),
    '/api/products/search': () => ok({ items: [TEA], totalCount: 1 }),
  }
  fetchMock = mockApi()
})

afterEach(() => vi.restoreAllMocks())

describe('the list', () => {
  it('starts with the first category and the page size of the config', async () => {
    await renderPage(ProductsPage, '/')

    expect(await screen.findByRole('heading', { name: 'Tea' })).toBeTruthy()
    expect(listQuestions()).toEqual([{ CategoryId: DRINKS.id, PageNumber: '1', PageSize: '10' }])
    expect(searchQuestions()).toEqual([])
    expect(screen.getByText('Number of products: 25')).toBeTruthy()
  })

  it('shows the price in the default currency and the stock, as the API returns them', async () => {
    await renderPage(ProductsPage, '/')

    const [tea, coffee] = await screen.findAllByRole('listitem')
    expect(within(tea as HTMLElement).getByText(/^USD\s1,234\.50$/)).toBeTruthy()
    expect(within(tea as HTMLElement).getByText('Available: 7')).toBeTruthy()
    expect(within(coffee as HTMLElement).getByText('No price in USD')).toBeTruthy()
    expect(within(coffee as HTMLElement).getByText('Available: 0')).toBeTruthy()
  })

  it('says when the API has converted the price', async () => {
    await renderPage(ProductsPage, '/')
    await screen.findByText(/^USD/)
    expect(screen.queryByText("Converted at today's exchange rate")).toBeNull()

    await choose('Currency', 'EUR')

    const [tea, coffee] = await screen.findAllByRole('listitem')
    await within(tea as HTMLElement).findByText("Converted at today's exchange rate")
    expect(within(tea as HTMLElement).getByText(/^EUR\s3\.50$/)).toBeTruthy()
    expect(within(coffee as HTMLElement).getByText('No price in EUR')).toBeTruthy()
  })

  it('shows the image of a product, from the address of the API', async () => {
    await renderPage(ProductsPage, '/')

    const image = await screen.findByAltText('Picture of Tea')
    expect(image.getAttribute('src')).toBe('http://api.test/api/files/file-1/content')
  })

  it('shows no broken image when there is none, or when it cannot be loaded', async () => {
    await renderPage(ProductsPage, '/')
    const image = await screen.findByAltText('Picture of Tea')
    expect(screen.getAllByRole('img')).toHaveLength(1)

    await fireEvent.error(image)

    await vi.waitFor(() => expect(screen.queryByRole('img')).toBeNull())
    expect(screen.getByRole('heading', { name: 'Tea' })).toBeTruthy()
  })

  it('shows the price in the currency that the user chooses, without asking the API again', async () => {
    const { router } = await renderPage(ProductsPage, '/')
    await screen.findByRole('heading', { name: 'Tea' })

    await choose('Currency', 'EUR')

    expect(await screen.findByText(/^EUR\s3\.50$/)).toBeTruthy()
    expect(router.currentRoute.value.query).toEqual({ currency: 'EUR' })
    expect(listQuestions()).toHaveLength(1)
  })

  it('goes to another page, which is kept in the address', async () => {
    const { router } = await renderPage(ProductsPage, '/')

    await fireEvent.click(await screen.findByRole('button', { name: 'Go to page 3' }))

    await vi.waitFor(() => expect(listQuestions().at(-1)).toMatchObject({ PageNumber: '3' }))
    expect(router.currentRoute.value.query).toEqual({ page: '3' })
    expect(await screen.findByRole('button', { name: 'Page 3, Current page' })).toBeTruthy()
  })

  it('goes one page further and back, and not past the ends', async () => {
    replies['/api/products'] = (query) => only(`Page ${query.get('PageNumber')}`)
    await renderPage(ProductsPage, '/?page=2')
    await screen.findByRole('heading', { name: 'Page 2' })

    await fireEvent.click(screen.getByRole('button', { name: 'Next page' }))
    await screen.findByRole('heading', { name: 'Page 3' })
    expect(screen.getByRole('button', { name: 'Next page' })).toHaveProperty('disabled', true)

    await fireEvent.click(screen.getByRole('button', { name: 'Previous page' }))
    await screen.findByRole('heading', { name: 'Page 2' })
    await fireEvent.click(screen.getByRole('button', { name: 'Previous page' }))
    await screen.findByRole('heading', { name: 'Page 1' })
    expect(screen.getByRole('button', { name: 'Previous page' })).toHaveProperty('disabled', true)
  })

  it('starts at the first page of another category', async () => {
    const { router } = await renderPage(ProductsPage, '/?page=2')
    await screen.findByRole('heading', { name: 'Tea' })

    await choose('Category', 'Sweets')

    await vi.waitFor(() =>
      expect(listQuestions().at(-1)).toMatchObject({ CategoryId: SWEETS.id, PageNumber: '1' }),
    )
    expect(router.currentRoute.value.query).toEqual({ category: SWEETS.id })
  })
})

describe('the search', () => {
  it('asks once, after the last key, and starts at the first page', async () => {
    const { router } = await renderPage(ProductsPage, '/?page=2')
    await screen.findByRole('heading', { name: 'Tea' })

    for (const text of ['t', 'te', ' tea ']) {
      await fireEvent.update(searchField(), text)
    }
    expect(searchQuestions()).toEqual([])
    await waitForDebounce()

    expect(searchQuestions()).toEqual([{ Text: 'tea', PageNumber: '1', PageSize: '10' }])
    expect(router.currentRoute.value.query).toEqual({ search: 'tea' })
    expect(await screen.findByText('Number of products: 1')).toBeTruthy()
  })

  it('does not wait when the user presses Enter or leaves the field', async () => {
    await renderPage(ProductsPage, '/')
    await screen.findByRole('heading', { name: 'Tea' })

    await fireEvent.update(searchField(), 'tea')
    await fireEvent.change(searchField())
    await vi.waitFor(() => expect(searchQuestions()).toHaveLength(1), { timeout: 100 })
    await waitForDebounce()

    expect(searchQuestions()).toHaveLength(1)
  })

  it('goes back to the category when the text is deleted', async () => {
    const { router } = await renderPage(ProductsPage, `/?search=tea&category=${SWEETS.id}`)
    await screen.findByRole('heading', { name: 'Tea' })
    expect(listQuestions()).toEqual([])

    await fireEvent.update(searchField(), '')
    await waitForDebounce()

    expect(listQuestions()).toMatchObject([{ CategoryId: SWEETS.id }])
    expect(router.currentRoute.value.query).toEqual({ category: SWEETS.id })
  })

  it('ends when the user chooses a category', async () => {
    const { router } = await renderPage(ProductsPage, '/?search=tea')
    await screen.findByRole('heading', { name: 'Tea' })

    await choose('Category', 'Drinks')

    await vi.waitFor(() => expect(listQuestions()).toMatchObject([{ CategoryId: DRINKS.id }]))
    expect(router.currentRoute.value.query).toEqual({ category: DRINKS.id })
    expect(searchField()).toHaveProperty('value', '')
  })
})

describe('a very fast typist', () => {
  /** Types without waiting for an answer, but slowly enough that every text is asked for. */
  async function searchFor(...texts: string[]) {
    for (const text of texts) {
      await fireEvent.update(searchField(), text)
      await waitForDebounce()
    }
  }

  it('sends one request for a whole text, however long the typing takes', async () => {
    await renderPage(ProductsPage, '/')
    await screen.findByRole('heading', { name: 'Tea' })
    const text = 'chamomile tea'

    for (let length = 1; length <= text.length; length++) {
      await fireEvent.update(searchField(), text.slice(0, length))
      await pause(config.search.debounceMs / 6)
    }
    await waitForDebounce()

    expect(searchQuestions()).toEqual([{ Text: text, PageNumber: '1', PageSize: '10' }])
  })

  it.each([
    { order: 'the newest first', arrivals: [2, 1, 0] },
    { order: 'the oldest first', arrivals: [0, 1, 2] },
    { order: 'the newest in the middle', arrivals: [1, 2, 0] },
  ])('sees only the answer to the last text, with $order', async ({ arrivals }) => {
    const texts = ['te', 'tea', 'teap']
    const { router } = await renderPage(ProductsPage, '/')
    await screen.findByRole('heading', { name: 'Tea' })
    const search = holdAnswers('/api/products/search')
    await searchFor(...texts)
    expect(searchQuestions().map(({ Text }) => Text)).toEqual(texts)
    expect(search.signals()).toEqual([true, true, false])

    for (const request of arrivals) {
      await search.answer(request, only(`Found for ${texts[request]}`))
      const isNewestThere = arrivals.indexOf(2) <= arrivals.indexOf(request)
      expect(productNames()).toEqual(isNewestThere ? ['Found for teap'] : ['Tea', 'قهوة'])
    }

    expect(searchField()).toHaveProperty('value', 'teap')
    expect(router.currentRoute.value.query).toEqual({ search: 'teap' })
  })

  it('does not see the error of an older text', async () => {
    await renderPage(ProductsPage, '/')
    await screen.findByRole('heading', { name: 'Tea' })
    const search = holdAnswers('/api/products/search')
    await searchFor('te', 'tea')

    await search.answer(1, only('Found for tea'))
    await search.answer(0, failed(422, 'The error of the old text.'))

    expect(productNames()).toEqual(['Found for tea'])
    expect(screen.queryByText('The error of the old text.')).toBeNull()
  })

  it('sees the second answer after typing the same text twice', async () => {
    await renderPage(ProductsPage, '/')
    await screen.findByRole('heading', { name: 'Tea' })
    const search = holdAnswers('/api/products/search')
    await searchFor('te', 'tea', 'te')
    expect(search.signals()).toEqual([true, true, false])

    await search.answer(2, only('The new answer'))
    await search.answer(0, only('The old answer'))

    expect(productNames()).toEqual(['The new answer'])
  })

  it('does not see the list of the category that comes after the search', async () => {
    const list = holdAnswers('/api/products')
    replies['/api/products/search'] = () => only('Found for tea')
    await renderPage(ProductsPage, '/')
    await vi.waitFor(() => expect(list.count()).toBe(1))
    await searchFor('tea')
    await screen.findByRole('heading', { name: 'Found for tea' })

    await list.answer(0, only('From the category'))

    expect(productNames()).toEqual(['Found for tea'])
  })

  it('sees the last page that was clicked, not the one that answers last', async () => {
    await renderPage(ProductsPage, '/')
    await screen.findByRole('heading', { name: 'Tea' })
    const list = holdAnswers('/api/products')
    for (const page of [2, 3]) {
      await fireEvent.click(screen.getByRole('button', { name: `Go to page ${page}` }))
      await vi.waitFor(() => expect(list.count()).toBe(page - 1))
    }

    await list.answer(1, only('Page 3'))
    await list.answer(0, only('Page 2'))

    expect(productNames()).toEqual(['Page 3'])
    expect(screen.getByRole('button', { name: 'Page 3, Current page' })).toBeTruthy()
  })
})

describe('the address', () => {
  it('brings back the search, the page and the currency after a refresh', async () => {
    replies['/api/products/search'] = () => ok({ items: [TEA], totalCount: 25 })

    await renderPage(ProductsPage, '/?search=tea&page=3&currency=EUR')

    expect(await screen.findByText(/^EUR\s3\.50$/)).toBeTruthy()
    expect(searchField()).toHaveProperty('value', 'tea')
    expect(searchQuestions()).toEqual([{ Text: 'tea', PageNumber: '3', PageSize: '10' }])
  })

  it('changes the page and the field with "back"', async () => {
    const { router } = await renderPage(ProductsPage, '/')
    await screen.findByRole('heading', { name: 'Tea' })
    await router.push('/?search=tea')
    await vi.waitFor(() => expect(searchField()).toHaveProperty('value', 'tea'))

    router.back()

    await vi.waitFor(() => expect(searchField()).toHaveProperty('value', ''))
    expect(await screen.findByText('Number of products: 25')).toBeTruthy()
    await waitForDebounce()
    expect(router.currentRoute.value.query).toEqual({})
  })

  it.each(['0', '-1', '1.5', 'abc', '99999999999', ''])(
    'opens the first page for the wrong page "%s"',
    async (page) => {
      await renderPage(ProductsPage, `/?page=${page}`)

      await screen.findByRole('heading', { name: 'Tea' })
      expect(listQuestions()).toMatchObject([{ PageNumber: '1' }])
    },
  )

  it('falls back to the first category and the default currency for unknown ones', async () => {
    await renderPage(ProductsPage, '/?category=nonsense&currency=XXX')

    expect(await screen.findByText(/^USD/)).toBeTruthy()
    expect(listQuestions()).toMatchObject([{ CategoryId: DRINKS.id }])
  })

  it('goes back to the page of a category that has more pages than the one after it', async () => {
    replies['/api/products'] = (query) =>
      ok({ items: [TEA], totalCount: query.get('CategoryId') === DRINKS.id ? 25 : 1 })
    const { router } = await renderPage(ProductsPage, '/?page=2')
    await screen.findByText('Number of products: 25')
    await choose('Category', 'Sweets')
    await screen.findByText('Number of products: 1')

    router.back()

    expect(await screen.findByRole('button', { name: 'Page 2, Current page' })).toBeTruthy()
    await waitForDebounce()
    expect(router.currentRoute.value.query).toEqual({ page: '2' })
  })

  it('leads to the last page when there are fewer pages', async () => {
    replies['/api/products'] = (query) =>
      ok({ items: query.get('PageNumber') === '3' ? [TEA] : [], totalCount: 25 })

    const { router } = await renderPage(ProductsPage, '/?page=9')

    expect(await screen.findByRole('heading', { name: 'Tea' })).toBeTruthy()
    expect(router.currentRoute.value.query).toEqual({ page: '3' })
  })
})

describe('leaving the page', () => {
  it('cancels the request that is still running, and asks for nothing more', async () => {
    replies['/api/products/search'] = () => new Promise<never>(() => {})
    const { router } = await renderPage(ProductsPage, '/?search=tea&page=2')
    await vi.waitFor(() => expect(searchQuestions()).toHaveLength(1))
    const signal = fetchMock.mock.lastCall?.[1]?.signal
    const callsBefore = fetchMock.mock.calls.length

    await fireEvent.update(searchField(), 'teapot')
    await router.push('/other')
    await waitForDebounce()

    expect(await screen.findByText('another page')).toBeTruthy()
    expect(signal?.aborted).toBe(true)
    expect(fetchMock).toHaveBeenCalledTimes(callsBefore)
    expect(router.currentRoute.value.fullPath).toBe('/other')
  })
})

describe('the states', () => {
  it('says that it is loading', async () => {
    replies['/api/products'] = () => new Promise<never>(() => {})

    await renderPage(ProductsPage, '/')

    expect(await screen.findByText('Loading...')).toBeTruthy()
    expect(screen.queryByRole('list')).toBeNull()
  })

  it('keeps the old rows, marked as busy, until the next page is there', async () => {
    const { router } = await renderPage(ProductsPage, '/')
    await screen.findByRole('heading', { name: 'Tea' })
    replies['/api/products'] = () => new Promise<never>(() => {})

    await router.push('/?page=2')

    expect(await screen.findByRole('progressbar')).toBeTruthy()
    expect(screen.getByRole('heading', { name: 'Tea' })).toBeTruthy()
  })

  it('says that a category has no products', async () => {
    replies['/api/products'] = () => ok({ items: [], totalCount: 0 })

    await renderPage(ProductsPage, '/')

    expect(await screen.findByText('There are no products here')).toBeTruthy()
    expect(screen.queryByRole('list')).toBeNull()
    expect(screen.queryByRole('navigation')).toBeNull()
  })

  it('says it too when there is not even a category', async () => {
    replies['/api/products/categories'] = () => ok({ items: [], totalCount: 0 })

    await renderPage(ProductsPage, '/')

    expect(await screen.findByText('There are no products here')).toBeTruthy()
    expect(listQuestions()).toEqual([])
  })

  it('says that a search found nothing, and names the text', async () => {
    replies['/api/products/search'] = () => ok({ items: [], totalCount: 0 })

    await renderPage(ProductsPage, '/?search=xyz')

    expect(await screen.findByText('No product was found')).toBeTruthy()
    expect(screen.getByText(/^No name starts with/).textContent).toContain('“xyz”')
  })

  it.each(['/api/products', '/api/products/categories', '/api/products/currencies'])(
    'shows the message of the API when %s fails, and tries again',
    async (path) => {
      const works = replies[path]
      replies[path] = () => failed(422, 'The message of the API.')
      await renderPage(ProductsPage, '/')
      expect(await screen.findByText('The message of the API.')).toBeTruthy()
      expect(screen.queryByRole('list')).toBeNull()

      Object.assign(replies, { [path]: works })
      await fireEvent.click(screen.getByRole('button', { name: 'Try again' }))

      expect(await screen.findByRole('heading', { name: 'Tea' })).toBeTruthy()
      expect(screen.queryByText('The message of the API.')).toBeNull()
    },
  )
})

it('shows the error of another page, and not the products of the page before', async () => {
  const { router } = await renderPage(ProductsPage, '/')
  await screen.findByRole('heading', { name: 'Tea' })
  replies['/api/products'] = () => failed(422, 'The message of the API.')

  await router.push('/?page=2')

  expect(await screen.findByText('The message of the API.')).toBeTruthy()
  expect(productNames()).toEqual([])
})

describe('in Arabic', () => {
  beforeEach(() => localStorage.setItem('orderflow.language', 'ar'))

  it('has every text in Arabic', async () => {
    await renderPage(ProductsPage, '/')

    expect(await screen.findByRole('heading', { name: 'المنتجات' })).toBeTruthy()
    expect(await screen.findByText('لا يوجد سعر بعملة USD')).toBeTruthy()
    expect(screen.getByRole('textbox', { name: 'ابحث عن منتج' })).toBeTruthy()
    expect(screen.getByText('المتوفر: 7')).toBeTruthy()
    expect(screen.getByRole('img', { name: 'صورة Tea' })).toBeTruthy()
  })

  it('has the empty state in Arabic', async () => {
    replies['/api/products/search'] = () => ok({ items: [], totalCount: 0 })

    await renderPage(ProductsPage, '/?search=xyz')

    expect(await screen.findByText('لم نجد أي منتج')).toBeTruthy()
  })

  it('keeps the order of the letters in a search and in the name of a category', async () => {
    replies['/api/products/search'] = () => ok({ items: [], totalCount: 0 })
    replies['/api/products/categories'] = () =>
      ok({ items: [{ ...DRINKS, name: 'Drinks!' }, SWEETS], totalCount: 2 })
    const { router } = await renderPage(ProductsPage, '/?search=Tea!')

    // Without its own direction, "Tea!" is shown as "!Tea" on an Arabic page.
    expect((await screen.findByText('Tea!')).tagName).toBe('BDI')
    const field = () => screen.getByRole('textbox', { name: 'ابحث عن منتج' })
    expect(field()).toHaveProperty('dir', 'auto')

    await router.push('/')

    expect((await screen.findByText('Drinks!')).tagName).toBe('BDI')
    // An empty field follows the page, or its cursor would stand on the wrong side.
    expect(field()).toHaveProperty('dir', '')
    await fireEvent.mouseDown(screen.getByRole('combobox', { name: 'الفئة' }))
    const option = await screen.findByRole('option', { name: 'Drinks!' })
    expect(within(option).getByText('Drinks!').tagName).toBe('BDI')
  })
})

it.each([
  ['en', 'Number of products: 12,345'],
  ['ar', `عدد المنتجات: ${new Intl.NumberFormat('ar').format(12_345)}`],
] as const)(
  'writes a large number of products the way of the language "%s"',
  async (language, text) => {
    replies['/api/products'] = () => ok({ items: [TEA], totalCount: 12_345 })
    const { i18n } = await renderPage(ProductsPage, '/')

    i18n.global.locale.value = language

    expect(await screen.findByText(text)).toBeTruthy()
  },
)

it('asks for the message of an error again in the language that the user changes to', async () => {
  replies['/api/products'] = () => failed(422, 'The message of the API.')
  const { i18n } = await renderPage(ProductsPage, '/')
  await screen.findByText('The message of the API.')
  replies['/api/products'] = () => failed(422, 'رسالة الواجهة.')

  i18n.global.locale.value = 'ar'

  expect(await screen.findByText('رسالة الواجهة.')).toBeTruthy()
})

it('shows nothing that Vue warns about', async () => {
  const warn = vi.spyOn(console, 'warn')

  await renderPage(ProductsPage, '/')
  await screen.findByRole('heading', { name: 'Tea' })

  expect(warn).not.toHaveBeenCalled()
})
