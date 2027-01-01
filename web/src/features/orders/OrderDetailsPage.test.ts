import { fireEvent, screen, within } from '@testing-library/vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { failed, mockApi, ok, type Answer, type Replies } from '../../../test/mockApi'
import { renderPage } from '../../../test/renderPage'
import { config } from '@/shared/config'
import OrderDetailsPage from './OrderDetailsPage.vue'

const READ = 'GET /api/orders/mine/o-1'
const PAYMENTS = 'GET /api/payments/mine'
const START = 'POST /api/payments'
const RETRY = 'POST /api/payments/pay-1/attempts'

const [CONFIRMED, PAID, CANCELLED] = [2, 3, 4]
const [PENDING, COMPLETED, FAILED, REFUNDED] = [1, 2, 3, 4]

const ORDER = {
  id: 'o-1',
  orderNumber: 'ORD-2026-000123',
  placedAt: '2026-12-31T14:05:00',
  status: CONFIRMED,
  currency: 'USD',
  // Not the sum of the lines: whoever calculates here shows another amount than the API.
  totalAmount: 1234.56,
  deliveryAddress: { street: '1 Main St', city: 'عمّان', postalCode: null, countryCode: 'JO' },
  items: [
    {
      productId: 'p-tea',
      productName: 'Tea',
      quantity: 2,
      unitPriceAmount: 4,
      lineTotalAmount: 7.77,
    },
    {
      productId: 'p-gone',
      productName: null,
      quantity: 1,
      unitPriceAmount: 1,
      lineTotalAmount: 1,
    },
  ],
}

let replies: Replies
let api: ReturnType<typeof mockApi>

const payment = (status: number) => ({
  id: 'pay-1',
  orderId: 'o-1',
  amount: 1234.56,
  currency: 'USD',
  status,
})
const payments = (...statuses: number[]) =>
  ok({ items: statuses.map(payment), totalCount: statuses.length })

const statusLine = () => screen.getByText(/^Status:/).textContent
const payButton = () => screen.findByRole('button', { name: /^Pay USD\s1,234\.56$/ })
const againButton = () => screen.findByRole('button', { name: /^Try to pay USD\s1,234\.56 again$/ })
const anyPayButton = () => screen.queryByRole('button', { name: /pay/i })

const open = () => renderPage(OrderDetailsPage, '/', { id: 'o-1' })

/** From now on the API knows this order and this payment. */
function nowIs(orderStatus: number, ...paymentStatuses: number[]) {
  replies[READ] = () => ok({ ...ORDER, status: orderStatus })
  replies[PAYMENTS] = () => payments(...paymentStatuses)
}

beforeEach(() => {
  replies = {}
  nowIs(CONFIRMED)
  api = mockApi(replies)
})

afterEach(() => {
  vi.useRealTimers()
  vi.restoreAllMocks()
})

describe('the details', () => {
  it('show the items, the address and the total as the API returns them', async () => {
    await open()

    expect(await screen.findByRole('heading', { name: 'Order ORD-2026-000123' })).toBeTruthy()
    const rows = screen.getAllByRole('row').slice(1)
    const texts = rows.map((row) =>
      within(row)
        .getAllByRole('cell')
        .map(({ textContent }) => textContent.trim().replace(/\s/g, ' ')),
    )
    expect(texts).toEqual([
      ['Tea', '2', 'USD 4.00', 'USD 7.77'],
      ['p-gone', '1', 'USD 1.00', 'USD 1.00'],
    ])
    expect(screen.getByText(/^Total:/).textContent).toMatch(/USD\s1,234\.56$/)
    expect(screen.getByText('عمّان')).toBeTruthy()
    expect(screen.queryByText(/You saw/)).toBeNull()
    expect(screen.getByRole('link', { name: 'My orders' }).getAttribute('href')).toBe('/orders')
  })

  it('say that the time is the one of the server, in both languages', async () => {
    const { i18n } = await open()
    const placed = await screen.findByText(/^Placed on/)
    expect(placed.textContent).toMatch(/Dec 31, 2026, 2:05\sPM \(server time\)$/)

    i18n.global.locale.value = 'ar'

    const arabic = await screen.findByText(/^تاريخ الطلب:/)
    expect(arabic.textContent).toMatch(/2:05\sم \(بتوقيت الخادم\)$/)
  })

  it('follow the status until it is final', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true })
    await open()
    await payButton()

    nowIs(CANCELLED)
    await vi.advanceTimersByTimeAsync(config.polling.statusMs)
    await vi.waitFor(() => expect(statusLine()).toContain('Cancelled'))
    expect(anyPayButton()).toBeNull()

    const reads = api.asked(READ).length
    await vi.advanceTimersByTimeAsync(5 * config.polling.statusMs)
    expect(api.asked(READ)).toHaveLength(reads)
  })

  it('go on with the status when the payments cannot be read', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true })
    replies[PAYMENTS] = () => failed(403, 'You are not allowed to do this.')
    await open()
    await screen.findByText('You are not allowed to do this.')

    replies[READ] = () => ok({ ...ORDER, status: CANCELLED })
    await vi.advanceTimersByTimeAsync(config.polling.statusMs)

    await vi.waitFor(() => expect(statusLine()).toContain('Cancelled'))
  })

  it('stay, with the button to pay, when the status cannot be read', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true })
    await open()
    await payButton()

    replies[READ] = () => failed(403, 'You are not allowed to do this.')
    await vi.advanceTimersByTimeAsync(config.polling.statusMs)

    await screen.findByText('You are not allowed to do this.')
    expect(screen.getAllByRole('row')).toHaveLength(3)
    expect(await payButton()).toHaveProperty('disabled', false)
  })

  it('of an order that is not there show the message, and nothing else', async () => {
    replies[READ] = () => failed(404, 'The order o-1 was not found.')
    await open()

    expect(await screen.findByText('The order o-1 was not found.')).toBeTruthy()
    expect(screen.queryByRole('table')).toBeNull()
    expect(api.asked(PAYMENTS)).toEqual([])
  })
})

describe('paying', () => {
  it('starts one payment for a double click, and then shows the paid order', async () => {
    replies[START] = () => {
      nowIs(PAID, COMPLETED)
      return { status: 201, body: payment(COMPLETED) }
    }
    await open()
    const button = await payButton()
    button.focus()

    fireEvent.click(button)
    fireEvent.click(button)

    const outcome = await screen.findByText('We have your payment. Thank you.')
    await vi.waitFor(() => expect(statusLine()).toContain('Paid'))
    expect(api.sent(START)).toEqual([{ orderId: 'o-1' }])
    expect(anyPayButton()).toBeNull()
    // The button is gone, and the focus is not lost with it.
    await vi.waitFor(() => expect(document.activeElement?.contains(outcome)).toBe(true))
    expect(document.activeElement).not.toBe(document.body)
  })

  it('tries the same payment again after a declined one', async () => {
    replies[START] = () => {
      nowIs(CONFIRMED, FAILED)
      return { status: 201, body: payment(FAILED) }
    }
    replies[RETRY] = () => {
      nowIs(PAID, COMPLETED)
      return ok(payment(COMPLETED))
    }
    await open()
    await fireEvent.click(await payButton())

    expect(await screen.findByText(/Your last payment was declined/)).toBeTruthy()
    await fireEvent.click(await againButton())

    await vi.waitFor(() => expect(statusLine()).toContain('Paid'))
    expect([api.sent(START).length, api.sent(RETRY).length]).toEqual([1, 1])
  })

  it('knows after a reload that a payment was declined', async () => {
    nowIs(CONFIRMED, FAILED)
    await open()

    expect(await againButton()).toBeTruthy()
    expect(screen.getByText(/Your last payment was declined/)).toBeTruthy()
  })

  it('tries the same payment again when the provider did not answer', async () => {
    replies[START] = () => {
      nowIs(CONFIRMED, PENDING)
      return failed(503, 'The payment service did not answer.')
    }
    replies[RETRY] = () => ok(payment(COMPLETED))
    await open()
    await fireEvent.click(await payButton())

    expect(await screen.findByText('The payment service did not answer.')).toBeTruthy()
    await fireEvent.click(await againButton())

    await vi.waitFor(() => expect(api.sent(RETRY)).toHaveLength(1))
    expect(api.sent(START)).toHaveLength(1)
  })

  it('says nothing about an older attempt next to the error of the last one', async () => {
    nowIs(CONFIRMED, FAILED)
    replies[RETRY] = () => failed(503, 'The payment service did not answer.')
    await open()
    await fireEvent.click(await againButton())

    expect(await screen.findByText('The payment service did not answer.')).toBeTruthy()
    expect(screen.queryByText(/Your last payment was declined/)).toBeNull()
  })

  it('knows after a reload that nobody knows the end of a payment', async () => {
    nowIs(CONFIRMED, PENDING)
    await open()

    expect(await againButton()).toBeTruthy()
    expect(screen.getByText(/you will not be charged twice/)).toBeTruthy()
  })

  it('disables the button for the time of a 429', async () => {
    replies[START] = () => failed(429, 'You sent too many requests.', { 'Retry-After': '1' })
    await open()
    await fireEvent.click(await payButton())

    expect(await screen.findByText('You sent too many requests.')).toBeTruthy()
    expect(screen.getByRole('timer').textContent).toContain('1')
    expect(await payButton()).toHaveProperty('disabled', true)

    await vi.waitFor(() => expect(screen.queryByRole('timer')).toBeNull(), 2_000)
    expect(await payButton()).toHaveProperty('disabled', false)
  })

  it('shows the order that was cancelled a moment before', async () => {
    replies[START] = () => {
      nowIs(CANCELLED)
      return failed(409, 'The order is not waiting for payment.')
    }
    await open()
    await fireEvent.click(await payButton())

    await vi.waitFor(() => expect(statusLine()).toContain('Cancelled'))
    expect(screen.getByText('The order is not waiting for payment.')).toBeTruthy()
    expect(anyPayButton()).toBeNull()
  })

  it.each([
    ['refunded', REFUNDED, /you got your money back/],
    ['not refunded yet', COMPLETED, /You will get your money back/],
  ])('says what became of money that came too late, %s', async (_, status, text) => {
    nowIs(CANCELLED, status)
    await open()

    expect(await screen.findByText(text)).toBeTruthy()
    expect(anyPayButton()).toBeNull()
  })

  it.each([
    ['cancelled order whose payment was declined', CANCELLED, FAILED],
    ['cancelled order that nobody paid', CANCELLED, undefined],
  ])('is not offered for a %s', async (_, orderStatus, paymentStatus) => {
    nowIs(orderStatus, ...(paymentStatus ? [paymentStatus] : []))
    await open()

    await vi.waitFor(() => expect(api.asked(PAYMENTS)).toHaveLength(1))
    await screen.findByRole('table')
    expect(anyPayButton()).toBeNull()
    expect(screen.queryByText(/payment/i)).toBeNull()
  })

  it('is not offered while nobody knows the payments, which can be read again', async () => {
    let answer: Answer = failed(403, 'You are not allowed to do this.')
    replies[PAYMENTS] = () => answer
    await open()
    await screen.findByText('You are not allowed to do this.')
    expect(anyPayButton()).toBeNull()

    answer = payments()
    await fireEvent.click(screen.getByRole('button', { name: 'Try again' }))

    expect(await payButton()).toBeTruthy()
  })
})
