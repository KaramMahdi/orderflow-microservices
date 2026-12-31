import { screen } from '@testing-library/vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { mockApi, ok, type Answer, type Replies } from '../../../test/mockApi'
import { renderPage } from '../../../test/renderPage'
import { config } from '@/shared/config'
import MyOrdersPage from './MyOrdersPage.vue'
import OrderDetailsPage from './OrderDetailsPage.vue'
import PlacedOrder from './PlacedOrder.vue'

const INTERVAL = config.polling.orderStatusMs
const LIST = 'GET /api/orders/mine'
const READ = 'GET /api/orders/mine/o-1'

const [CONFIRMED, PAID] = [2, 3]

const order = (status: number) => ({
  id: 'o-1',
  orderNumber: 'ORD-2026-000001',
  status,
  currency: 'USD',
  totalAmount: 8,
  deliveryAddress: { street: '1 Main St', city: 'Amman', countryCode: 'JO' },
  items: [],
})
const page = (status: number) => ok({ items: [order(status)], totalCount: 25 })

/** Every screen that follows a status, with the request that it repeats. */
const SCREENS = [
  { name: 'the list', component: MyOrdersPage, props: {}, request: LIST },
  { name: 'the details', component: OrderDetailsPage, props: { id: 'o-1' }, request: READ },
  {
    name: 'the placed order',
    component: PlacedOrder,
    props: { placed: order(CONFIRMED), pricesBefore: new Map() },
    request: READ,
  },
]

let replies: Replies
let api: ReturnType<typeof mockApi>
/** The timers of the polling that were started and not cleared. */
let running: Set<unknown>

const pass = (ms: number) => vi.advanceTimersByTimeAsync(ms)

function nowIs(status: number) {
  replies[LIST] = () => page(status)
  replies[READ] = () => ok(order(status))
}

function watchPollingTimers() {
  running = new Set()
  const { setInterval: start, clearInterval: stop } = globalThis
  vi.spyOn(globalThis, 'setInterval').mockImplementation((callback, delay) => {
    const timer = start(callback, delay)
    if (delay === INTERVAL) {
      running.add(timer)
    }
    return timer
  })
  vi.spyOn(globalThis, 'clearInterval').mockImplementation((timer) => {
    running.delete(timer)
    stop(timer)
  })
}

beforeEach(() => {
  vi.useFakeTimers({ shouldAdvanceTime: true })
  watchPollingTimers()
  replies = { 'GET /api/payments/mine': () => ok({ items: [], totalCount: 0 }) }
  nowIs(CONFIRMED)
  api = mockApi(replies)
})

afterEach(() => {
  vi.restoreAllMocks()
  vi.useRealTimers()
})

describe.each(SCREENS)('$name', ({ component, props, request }) => {
  const reads = () => api.asked(request).length

  it('has one timer, and none after the user has left', async () => {
    const { router } = await renderPage(component, '/', props)
    await screen.findByText('ORD-2026-000001')
    await pass(2 * INTERVAL)
    expect([running.size, reads()]).toEqual([1, 3])

    await router.push('/other')
    await screen.findByText('another page')
    expect(running.size).toBe(0)

    await pass(10 * INTERVAL)
    expect(reads()).toBe(3)
  })

  it('starts no timer for an answer that comes after the user has left', async () => {
    let answer: ((late: Answer) => void) | undefined
    const { router } = await renderPage(component, '/', props)
    await screen.findByText('ORD-2026-000001')
    await pass(1)
    replies[request] = () => new Promise((resolve) => (answer = resolve))
    await pass(INTERVAL)
    expect([reads(), api.isLastCancelled()]).toEqual([2, false])

    await router.push('/other')
    await screen.findByText('another page')
    expect(api.isLastCancelled()).toBe(true)
    answer?.(request === LIST ? page(CONFIRMED) : ok(order(CONFIRMED)))
    await pass(10 * INTERVAL)

    expect([running.size, reads()]).toEqual([0, 2])
  })

  it('leaves no timer behind after many visits', async () => {
    const { router } = await renderPage(component, '/', props)
    for (let visit = 0; visit < 5; visit++) {
      await screen.findByText('ORD-2026-000001')
      await pass(1)
      expect(running.size).toBe(1)
      await router.push('/other')
      await screen.findByText('another page')
      expect(running.size).toBe(0)
      await router.push('/')
    }
  })

  it('has no timer once nothing can change', async () => {
    await renderPage(component, '/', props)
    await screen.findByText('ORD-2026-000001')

    nowIs(PAID)
    await pass(INTERVAL)
    await screen.findByText('Paid')

    expect(running.size).toBe(0)
  })
})

it('has one timer in the list, also after other pages and another language', async () => {
  const { router, i18n } = await renderPage(MyOrdersPage, '/')
  await screen.findByText('ORD-2026-000001')

  for (const address of ['/?page=2', '/?page=3', '/?page=2']) {
    await router.push(address)
    await pass(1)
  }
  i18n.global.locale.value = 'ar'
  await screen.findByText('مؤكد، بانتظار الدفع')
  await pass(1)
  expect(running.size).toBe(1)

  const before = api.asked(LIST).length
  await pass(INTERVAL)
  expect(api.asked(LIST).slice(before)).toEqual([{ PageNumber: '2', PageSize: '10' }])
})
