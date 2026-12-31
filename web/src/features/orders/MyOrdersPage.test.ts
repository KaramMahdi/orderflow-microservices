import { fireEvent, screen, within } from '@testing-library/vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { failed, mockApi, ok, type Answer, type Replies } from '../../../test/mockApi'
import { renderPage } from '../../../test/renderPage'
import { config } from '@/shared/config'
import MyOrdersPage from './MyOrdersPage.vue'

const LIST = 'GET /api/orders/mine'
const INTERVAL = config.polling.statusMs

const order = (number: number, status: number) => ({
  id: `o-${number}`,
  orderNumber: `ORD-2026-00000${number}`,
  placedAt: '2026-12-31T14:05:00',
  status,
  currency: 'USD',
  totalAmount: 1234.5,
})
const PLACED = order(1, 1)
const CONFIRMED = order(2, 2)
const PAID = order(3, 3)
const CANCELLED = order(4, 4)

let replies: Replies
let api: ReturnType<typeof mockApi>

const page = (items: unknown[], totalCount = items.length) => ok({ items, totalCount })
const reads = () => api.asked(LIST).length
const statusOf = (number: number) =>
  within(screen.getByRole('row', { name: new RegExp(`00000${number}`) })).getAllByRole('cell')[1]
    ?.textContent

/** Lets the time of the page pass, and with it the answers that come at once. */
const pass = (ms: number) => vi.advanceTimersByTimeAsync(ms)

function setVisibility(state: DocumentVisibilityState) {
  vi.spyOn(document, 'visibilityState', 'get').mockReturnValue(state)
  document.dispatchEvent(new Event('visibilitychange', { bubbles: true }))
}

beforeEach(() => {
  vi.useFakeTimers({ shouldAdvanceTime: true })
  replies = { [LIST]: () => page([CONFIRMED, PAID]) }
  api = mockApi(replies)
})

afterEach(() => {
  vi.useRealTimers()
  vi.restoreAllMocks()
})

describe('the list', () => {
  it('shows every order as the API returns it, with a link to its details', async () => {
    replies[LIST] = () => page([PLACED, CONFIRMED, PAID, CANCELLED, order(5, 99)])
    await renderPage(MyOrdersPage, '/')

    const link = await screen.findByRole('link', { name: 'ORD-2026-000002' })
    expect(link.getAttribute('href')).toBe('/orders/o-2')
    const cells = within(screen.getByRole('row', { name: /000002/ })).getAllByRole('cell')
    expect(cells[2]?.textContent.trim()).toMatch(/^USD\s1,234\.50$/)
    expect(cells[3]?.textContent.trim()).toMatch(/^Dec 31, 2026, 2:05\sPM$/)
    expect(screen.getByRole('columnheader', { name: 'Date (server time)' })).toBeTruthy()
    expect([1, 2, 3, 4, 5].map(statusOf)).toEqual([
      'Placed',
      'Confirmed, waiting for payment',
      'Paid',
      'Cancelled',
      'Unknown. Reload the page.',
    ])
    expect(api.asked(LIST)[0]).toEqual({ PageNumber: '1', PageSize: '10' })
  })

  it('translates the statuses', async () => {
    replies[LIST] = () => page([PLACED, CONFIRMED, PAID, CANCELLED])
    const { i18n } = await renderPage(MyOrdersPage, '/')
    i18n.global.locale.value = 'ar'

    await screen.findByRole('heading', { name: 'طلباتي' })
    await screen.findByRole('link', { name: 'ORD-2026-000001' })
    expect(screen.getByRole('columnheader', { name: 'التاريخ (بتوقيت الخادم)' })).toBeTruthy()
    expect([1, 2, 3, 4].map(statusOf)).toEqual([
      'تم الإرسال',
      'مؤكد، بانتظار الدفع',
      'مدفوع',
      'ملغى',
    ])
  })

  it('keeps the page in the address', async () => {
    replies[LIST] = () => page([PAID], 25)
    const { router } = await renderPage(MyOrdersPage, '/?page=2')
    await screen.findByRole('link', { name: 'ORD-2026-000003' })

    await fireEvent.click(screen.getByRole('button', { name: /page 3/i }))
    await vi.waitFor(() => expect(router.currentRoute.value.query).toEqual({ page: '3' }))
    await vi.waitFor(() => expect(api.asked(LIST).at(-1)?.PageNumber).toBe('3'))

    router.back()
    await vi.waitFor(() => expect(router.currentRoute.value.query).toEqual({ page: '2' }))
    expect(api.asked(LIST)[0]?.PageNumber).toBe('2')
  })

  it('shows the old rows until the next page is there, and then only its own', async () => {
    replies[LIST] = () => page([PAID], 25)
    const { router } = await renderPage(MyOrdersPage, '/')
    await screen.findByRole('link', { name: 'ORD-2026-000003' })

    let release: ((answer: Answer) => void) | undefined
    replies[LIST] = () => new Promise((resolve) => (release = resolve))
    await router.push('/?page=2')
    await vi.waitFor(() => expect(reads()).toBe(2))
    expect(screen.getByRole('link', { name: 'ORD-2026-000003' })).toBeTruthy()

    release?.(page([CANCELLED], 25))
    expect(await screen.findByRole('link', { name: 'ORD-2026-000004' })).toBeTruthy()
    expect(screen.queryByRole('link', { name: 'ORD-2026-000003' })).toBeNull()
  })

  it('reads a page again that could not be read', async () => {
    replies[LIST] = () => page([PAID], 25)
    const { router } = await renderPage(MyOrdersPage, '/')
    await screen.findByRole('link', { name: 'ORD-2026-000003' })

    replies[LIST] = () => failed(403, 'You are not allowed to do this.')
    await router.push('/?page=2')
    await screen.findByText('You are not allowed to do this.')
    expect(screen.queryByRole('link', { name: 'ORD-2026-000003' })).toBeNull()

    replies[LIST] = () => page([CANCELLED], 25)
    await fireEvent.click(screen.getByRole('button', { name: 'Try again' }))
    expect(await screen.findByRole('link', { name: 'ORD-2026-000004' })).toBeTruthy()
    expect(api.asked(LIST).at(-1)?.PageNumber).toBe('2')
  })

  it('goes to the last page when the address names one that is no longer there', async () => {
    replies[LIST] = () => page([], 12)
    const { router } = await renderPage(MyOrdersPage, '/?page=9')

    await vi.waitFor(() => expect(router.currentRoute.value.query).toEqual({ page: '2' }))
  })

  it.each([
    ['without orders', page([])],
    ['whose details we do not have', failed(404, 'You are not registered as a customer yet.')],
  ])('leads a user %s to the first order', async (_, answer) => {
    replies[LIST] = () => answer
    await renderPage(MyOrdersPage, '/')

    expect(await screen.findByText('You have no orders yet')).toBeTruthy()
    expect(screen.getByRole('link', { name: 'New order' }).getAttribute('href')).toBe('/orders/new')
    expect(screen.queryByText(/not registered/)).toBeNull()

    await pass(3 * INTERVAL)
    expect(reads()).toBe(1)
  })

  it('shows the message of an error, and reads again with the button', async () => {
    replies[LIST] = () => failed(403, 'You are not allowed to do this.')
    await renderPage(MyOrdersPage, '/')
    await screen.findByText('You are not allowed to do this.')

    replies[LIST] = () => page([PAID])
    await fireEvent.click(screen.getByRole('button', { name: 'Try again' }))

    expect(await screen.findByRole('link', { name: 'ORD-2026-000003' })).toBeTruthy()
    expect(screen.queryByText('You are not allowed to do this.')).toBeNull()
  })
})

describe('a status that can change', () => {
  it('is read again until every order is final', async () => {
    let answer = page([CONFIRMED, PAID])
    replies[LIST] = () => answer
    await renderPage(MyOrdersPage, '/')
    await vi.waitFor(() => expect(statusOf(2)).toBe('Confirmed, waiting for payment'))
    expect(reads()).toBe(1)

    await pass(INTERVAL)
    expect(reads()).toBe(2)

    answer = page([{ ...CONFIRMED, status: 4 }, PAID])
    await pass(INTERVAL)
    await vi.waitFor(() => expect(statusOf(2)).toBe('Cancelled'))
    expect(reads()).toBe(3)

    await pass(5 * INTERVAL)
    expect(reads()).toBe(3)
  })

  it('changes its own row and nothing else, and the focus stays', async () => {
    const rows = () => screen.getAllByRole('row').map(({ textContent }) => textContent)
    replies[LIST] = () => page([PLACED, CONFIRMED, PAID], 25)
    await renderPage(MyOrdersPage, '/')
    const link = await screen.findByRole('link', { name: 'ORD-2026-000002' })
    link.focus()
    const before = rows()

    replies[LIST] = () => page([PLACED, { ...CONFIRMED, status: 3 }, PAID], 25)
    await pass(INTERVAL)
    await vi.waitFor(() => expect(statusOf(2)).toBe('Paid'))

    const changed = rows().flatMap((row, index) => (row === before[index] ? [] : [index]))
    expect(changed).toEqual([2])
    expect(document.activeElement).toBe(link)
  })

  it('is read only for the page on the screen', async () => {
    replies[LIST] = () => page([CONFIRMED], 25)
    const { router } = await renderPage(MyOrdersPage, '/')
    await screen.findByRole('link', { name: 'ORD-2026-000002' })

    replies[LIST] = () => page([PAID], 25)
    await router.push('/?page=2')
    await screen.findByRole('link', { name: 'ORD-2026-000003' })
    await pass(5 * INTERVAL)
    // Every order of page 2 is final, and nobody sees page 1.
    expect(api.asked(LIST).map(({ PageNumber }) => PageNumber)).toEqual(['1', '2'])
  })

  it('is read by the button, which alone shows that it works', async () => {
    const button = () => screen.getByRole('button', { name: 'Refresh' })
    let release: ((answer: Answer) => void) | undefined
    await renderPage(MyOrdersPage, '/')
    await screen.findByRole('link', { name: 'ORD-2026-000002' })

    replies[LIST] = () => new Promise((resolve) => (release = resolve))
    await pass(INTERVAL)
    expect(reads()).toBe(2)
    expect(button().getAttribute('aria-busy')).toBeNull()
    release?.(page([CONFIRMED]))
    await pass(1)

    await fireEvent.click(button())
    expect(reads()).toBe(3)
    expect(button().getAttribute('aria-busy')).toBe('true')
    release?.(page([{ ...CONFIRMED, status: 3 }]))

    await vi.waitFor(() => expect(statusOf(2)).toBe('Paid'))
    await vi.waitFor(() => expect(button().getAttribute('aria-busy')).toBeNull())
  })

  it('is not read while the page is hidden, and at once when the user is back', async () => {
    await renderPage(MyOrdersPage, '/')
    await screen.findByRole('link', { name: 'ORD-2026-000002' })

    setVisibility('hidden')
    await pass(5 * INTERVAL)
    expect(reads()).toBe(1)

    setVisibility('visible')
    await pass(1)
    expect(reads()).toBe(2)
    await pass(INTERVAL)
    expect(reads()).toBe(3)
  })

  it('is not read after the user has left, and the last request is cancelled', async () => {
    const { router } = await renderPage(MyOrdersPage, '/')
    await screen.findByRole('link', { name: 'ORD-2026-000002' })
    replies[LIST] = () => new Promise(() => {})
    await pass(INTERVAL)
    expect([reads(), api.isLastCancelled()]).toEqual([2, false])

    await router.push('/other')
    await screen.findByText('another page')
    await pass(5 * INTERVAL)

    expect([reads(), api.isLastCancelled()]).toEqual([2, true])
  })

  it('goes on after an error that can pass, with the old rows and the message', async () => {
    await renderPage(MyOrdersPage, '/')
    await screen.findByRole('link', { name: 'ORD-2026-000002' })

    replies[LIST] = () => failed(503, 'The service is not available right now.')
    await pass(2 * INTERVAL)
    expect(await screen.findByText('The service is not available right now.')).toBeTruthy()
    expect(statusOf(2)).toBe('Confirmed, waiting for payment')

    replies[LIST] = () => page([{ ...CONFIRMED, status: 3 }])
    await pass(2 * INTERVAL)
    await vi.waitFor(() => expect(statusOf(2)).toBe('Paid'))
    expect(screen.queryByText('The service is not available right now.')).toBeNull()
  })

  it('stops after an error that stays', async () => {
    await renderPage(MyOrdersPage, '/')
    await screen.findByRole('link', { name: 'ORD-2026-000002' })

    replies[LIST] = () => failed(403, 'You are not allowed to do this.')
    await pass(5 * INTERVAL)

    expect(reads()).toBe(2)
  })

  it.each([
    ['that stays', failed(403, 'The API says no.')],
    ['that can pass', failed(503, 'The API says no.')],
  ])('an error %s stops neither the pages nor the button', async (_, error) => {
    replies[LIST] = () => page([CONFIRMED, PAID], 25)
    await renderPage(MyOrdersPage, '/')
    await screen.findByRole('link', { name: 'ORD-2026-000002' })
    replies[LIST] = () => error
    await pass(2 * INTERVAL)
    await screen.findByText('The API says no.')
    expect(screen.getAllByRole('row')).toHaveLength(3)

    replies[LIST] = () => page([PLACED], 25)
    await fireEvent.click(screen.getByRole('button', { name: /page 2/i }))
    await screen.findByRole('link', { name: 'ORD-2026-000001' })
    expect(screen.queryByText('The API says no.')).toBeNull()

    // The new page is followed as if nothing had happened.
    replies[LIST] = () => page([{ ...PLACED, status: 4 }], 25)
    await pass(INTERVAL)
    await vi.waitFor(() => expect(statusOf(1)).toBe('Cancelled'))
  })

  it('is followed again after the button has helped against an error that stays', async () => {
    await renderPage(MyOrdersPage, '/')
    await screen.findByRole('link', { name: 'ORD-2026-000002' })
    replies[LIST] = () => failed(403, 'The API says no.')
    await pass(INTERVAL)
    await screen.findByText('The API says no.')

    replies[LIST] = () => page([CONFIRMED])
    await fireEvent.click(screen.getByRole('button', { name: 'Refresh' }))
    await vi.waitFor(() => expect(screen.queryByText('The API says no.')).toBeNull())
    const before = reads()
    await pass(2 * INTERVAL)

    expect(reads()).toBe(before + 2)
  })
})
