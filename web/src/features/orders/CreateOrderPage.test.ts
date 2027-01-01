import { fireEvent, screen, within } from '@testing-library/vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { apiField, apiMessage, type MessageKey } from '../../../test/apiMessage'
import { failed, mockApi, ok, type Answer, type Replies } from '../../../test/mockApi'
import { renderPage } from '../../../test/renderPage'
import CreateOrderPage from './CreateOrderPage.vue'

const ADDRESS = { street: '1 Main St', city: 'Amman', postalCode: null, countryCode: 'JO' }
const CUSTOMER = { id: 'c-1', name: 'Karam', email: 'karam@example.com', address: ADDRESS }
const TEA = {
  id: 'p-tea',
  sku: 'TEA-1',
  name: 'Tea',
  imageFileId: null,
  prices: [
    { amount: 3.5, currency: 'EUR', isConverted: true },
    { amount: 4, currency: 'USD', isConverted: false },
  ],
  available: 7,
}
const COFFEE = { ...TEA, id: 'p-coffee', sku: 'COF-1', name: 'قهوة', available: 1 }

const ORDER = {
  id: 'o-1',
  orderNumber: 'ORD-2026-000123',
  placedAt: '2026-12-30T14:05:00',
  status: 2,
  currency: 'USD',
  totalAmount: 8,
  deliveryAddress: ADDRESS,
  items: [
    {
      productId: 'p-tea',
      productName: 'Tea',
      quantity: 2,
      unitPriceAmount: 4,
      lineTotalAmount: 8,
    },
  ],
}

const CREATE = 'POST /api/orders'
const READ_ORDER = 'GET /api/orders/mine/o-1'
const SEARCH = 'GET /api/products/search'

let replies: Replies
let api: ReturnType<typeof mockApi>

const field = (name: string) => screen.getByRole('textbox', { name })
const statusLine = () => screen.getByText(/^Status:/)
const placeButton = () => screen.getByRole('button', { name: 'Place the order' })
/** Every amount on the page, such as 4.00. */
const amounts = () => document.body.textContent.match(/\d[\d,]*\.\d{2}/g) ?? []

async function choose(name: string, option: string) {
  await fireEvent.mouseDown(screen.getByRole('combobox', { name }))
  await fireEvent.click(await screen.findByRole('option', { name: option }))
}

async function pick(name: RegExp) {
  const search = screen.getByRole('combobox', { name: 'Add a product' })
  await fireEvent.focus(search)
  await fireEvent.update(search, 'text')
  await fireEvent.click(await screen.findByRole('option', { name }))
}

async function openWithTea() {
  const page = await renderPage(CreateOrderPage, '/')
  await screen.findByRole('button', { name: 'Place the order' })
  await pick(/^Tea/)
  await screen.findByRole('heading', { name: 'Tea' })
  return page
}

beforeEach(() => {
  replies = {
    'GET /api/customers/me': () => ok(CUSTOMER),
    'GET /api/products/currencies': () => ok({ supported: ['USD', 'EUR'], default: 'USD' }),
    [SEARCH]: () => ok({ items: [TEA, COFFEE], totalCount: 2 }),
    [CREATE]: () => ({ status: 201, body: ORDER }),
    [READ_ORDER]: () => ok(ORDER),
    'GET /api/payments/mine': () => ok({ items: [], totalCount: 0 }),
  }
  api = mockApi(replies)
})

afterEach(() => vi.restoreAllMocks())

describe('the draft', () => {
  it('has no list before the first product, and one with it', async () => {
    await renderPage(CreateOrderPage, '/')
    expect(await screen.findByText('Add at least one product.')).toBeTruthy()
    expect(screen.queryByRole('list')).toBeNull()

    await pick(/^Tea/)

    expect(within(await screen.findByRole('list')).getAllByRole('listitem')).toHaveLength(1)
  })

  it('is sent with one currency, every product once, and the address of the customer', async () => {
    await openWithTea()
    await pick(/^Tea/)
    await pick(/^قهوة/)
    await choose('Currency', 'EUR')

    await fireEvent.click(placeButton())

    await vi.waitFor(() =>
      expect(api.sent(CREATE)).toEqual([
        {
          currency: 'EUR',
          deliveryAddress: ADDRESS,
          items: [
            { productId: 'p-tea', quantity: 2 },
            { productId: 'p-coffee', quantity: 1 },
          ],
        },
      ]),
    )
  })

  it('shows the price in the chosen currency and the stock, as the API returns them', async () => {
    await openWithTea()
    const line = within(screen.getByRole('listitem'))
    expect(line.getByText(/^USD\s4\.00$/)).toBeTruthy()
    expect(line.getByText('Available: 7')).toBeTruthy()

    await choose('Currency', 'EUR')

    expect(await line.findByText(/^EUR\s3\.50$/)).toBeTruthy()
  })

  it('cannot be sent without a product, and a product can be removed again', async () => {
    await openWithTea()
    expect(placeButton()).toHaveProperty('disabled', false)

    await fireEvent.click(screen.getByRole('button', { name: 'Remove Tea' }))

    expect(await screen.findByText('Add at least one product.')).toBeTruthy()
    expect(placeButton()).toHaveProperty('disabled', true)
  })

  it('takes another quantity and another address, and does not send an empty field', async () => {
    await openWithTea()
    await fireEvent.update(field('Quantity Tea'), '')
    await fireEvent.update(field('City'), '')
    await fireEvent.click(placeButton())
    // The quantity is the last field that was made, and the first one on the screen.
    await vi.waitFor(() => expect(document.activeElement).toBe(field('Quantity Tea')))
    expect(await screen.findAllByText('Please fill in this field.')).toHaveLength(2)
    expect(api.sent(CREATE)).toEqual([])

    await fireEvent.update(field('Quantity Tea'), '5')
    await fireEvent.update(field('City'), 'Irbid')
    await fireEvent.click(placeButton())

    await vi.waitFor(() =>
      expect(api.sent(CREATE)).toEqual([
        {
          currency: 'USD',
          deliveryAddress: { ...ADDRESS, city: 'Irbid' },
          items: [{ productId: 'p-tea', quantity: 5 }],
        },
      ]),
    )
  })

  it('has no total, because only the API knows it', async () => {
    await openWithTea()
    await fireEvent.update(field('Quantity Tea'), '3')
    await pick(/^قهوة/)
    await screen.findByRole('heading', { name: 'قهوة' })

    // The price of one piece of either. Neither 12.00 for three of them, nor 16.00 for everything.
    expect(new Set(amounts())).toEqual(new Set(['4.00']))
    expect(
      screen.getByText('You see the total after you place the order. You pay later.'),
    ).toBeTruthy()
  })

  it('stays when the language changes', async () => {
    const { i18n } = await openWithTea()
    await fireEvent.update(field('Quantity Tea'), '3')
    await fireEvent.update(field('City'), 'Irbid')

    i18n.global.locale.value = 'ar'

    expect(await screen.findByRole('button', { name: 'إرسال الطلب' })).toBeTruthy()
    expect(field('الكمية Tea')).toHaveProperty('value', '3')
    expect(field('المدينة')).toHaveProperty('value', 'Irbid')
  })

  it('keeps the order of the letters in names and addresses of the other direction', async () => {
    await renderPage(CreateOrderPage, '/')
    const search = await screen.findByRole('combobox', { name: 'Add a product' })
    await fireEvent.focus(search)
    await fireEvent.update(search, 'text')

    // Without it, "3 in 1 coffee" is shown as "in 1 coffee 3" on an Arabic page.
    expect((await screen.findByText('قهوة')).tagName).toBe('BDI')
    expect(field('City')).toHaveProperty('dir', 'auto')
    // An empty field follows the page, or its cursor would stand on the wrong side.
    expect(field('Postal code (optional)')).toHaveProperty('dir', '')
  })

  it('searches once, after the last key', async () => {
    await renderPage(CreateOrderPage, '/')
    const search = await screen.findByRole('combobox', { name: 'Add a product' })
    await fireEvent.focus(search)

    for (const text of ['t', 'te', ' tea ']) {
      await fireEvent.update(search, text)
    }
    await screen.findByRole('option', { name: /^Tea/ })

    expect(api.asked(SEARCH)).toEqual([{ Text: 'tea', PageNumber: '1', PageSize: '10' }])
  })
})

describe('sending', () => {
  it('sends one order for a double click', async () => {
    await openWithTea()
    const button = placeButton()

    fireEvent.click(button)
    fireEvent.click(button)

    await screen.findByText('ORD-2026-000123')
    expect(api.sent(CREATE)).toHaveLength(1)
  })

  // Everything that the API can answer to an order that it refuses.
  describe.each([
    ['en', 'Place the order', 'My orders'],
    ['ar', 'إرسال الطلب', 'طلباتي'],
  ] as const)('refused, in the language %s', (language, buttonName, linkName) => {
    it.each<[number, MessageKey, ...unknown[]]>([
      // The stock and the products
      [409, 'Catalog.OutOfStock', 'Tea', 9],
      [404, 'Catalog.StockItemNotFound', 'Tea'],
      [409, 'Orders.ProductNotAvailable', 'Tea'],
      [409, 'Orders.ProductHasNoPrice', 'Tea', 'USD'],
      [404, 'Catalog.ProductNotFound', 'p-tea'],
      [409, 'Common.Conflict'],
      // The validation
      [422, 'Orders.OrderHasNoItems'],
      [422, 'Orders.QuantityNotPositive', 'p-tea', 0],
      [422, 'Orders.DuplicateProduct', 'p-tea'],
      [422, 'Common.CurrencyNotSupported', 'JPY', 'USD, EUR'],
      [422, 'Common.CountryCodeInvalid', 'XXX'],
      [422, 'Common.FieldRequired', apiField(language, 'Street')],
      [422, 'Common.FieldTooLong', apiField(language, 'Street'), 200],
      [400, 'Common.BadRequest'],
    ])('with %i %s, says why and keeps the draft', async (status, key, ...values) => {
      const message = apiMessage(language, key, ...values)
      replies[CREATE] = () => failed(status, message)
      const { i18n } = await openWithTea()
      i18n.global.locale.value = language
      const button = await screen.findByRole('button', { name: buttonName })

      await fireEvent.click(button)

      const alert = await screen.findByText(message)
      // After the button it would be below the end of the screen, where nobody sees it.
      expect(alert.compareDocumentPosition(button)).toBe(Node.DOCUMENT_POSITION_FOLLOWING)
      expect(screen.getByRole('heading', { name: 'Tea' })).toBeTruthy()
      // The link stands in the hint that the order may exist. A refused one does not.
      expect(screen.queryByRole('link', { name: linkName })).toBeNull()
      expect(screen.queryByRole('timer')).toBeNull()
      await vi.waitFor(() => expect(button).toHaveProperty('disabled', false))
      expect(api.sent(CREATE)).toHaveLength(1)
    })
  })

  it('keeps the message of the API readable when the language changes after it', async () => {
    const message = apiMessage('ar', 'Common.Conflict')
    replies[CREATE] = () => failed(409, message)
    const { i18n } = await openWithTea()
    await fireEvent.click(placeButton())
    await screen.findByText(message)

    i18n.global.locale.value = 'ar'
    await screen.findByRole('button', { name: 'إرسال الطلب' })
    i18n.global.locale.value = 'en'
    await screen.findByRole('button', { name: 'Place the order' })

    // It keeps its language, so it needs its own direction: its full stop stood at the wrong end.
    expect(screen.getByText(message).tagName).toBe('BDI')
  })

  it('counts the time of a 429 down with a disabled button, and then lets the user try again', async () => {
    replies[CREATE] = () =>
      failed(429, 'You sent too many requests.', {
        'Retry-After': '2',
        'Content-Type': 'application/json',
      })
    await openWithTea()

    await fireEvent.click(placeButton())

    expect(await screen.findByText('You sent too many requests.')).toBeTruthy()
    expect(screen.getByRole('timer').textContent).toContain('2')
    expect(placeButton()).toHaveProperty('disabled', true)
    await vi.waitFor(() => expect(screen.getByRole('timer').textContent).toContain('1'), 1_500)
    await vi.waitFor(() => expect(screen.queryByRole('timer')).toBeNull(), 1_500)
    expect(screen.queryByText('You sent too many requests.')).toBeNull()
    expect(placeButton()).toHaveProperty('disabled', false)
    expect(api.sent(CREATE)).toHaveLength(1)

    replies[CREATE] = () => ({ status: 201, body: ORDER })
    await fireEvent.click(placeButton())
    expect(await screen.findByText('ORD-2026-000123')).toBeTruthy()
  })

  it('says that the order may exist when no answer came, and does not send it again', async () => {
    replies[CREATE] = () => Promise.reject(new TypeError('Failed to fetch'))
    await openWithTea()

    await fireEvent.click(placeButton())

    expect(await screen.findByText(/The server did not answer/)).toBeTruthy()
    expect(screen.getByText(/may have been placed/)).toBeTruthy()
    expect(screen.getByRole('link', { name: 'My orders' }).getAttribute('href')).toBe('/orders')
    expect(api.sent(CREATE)).toHaveLength(1)
  })
})

describe('the placed order', () => {
  async function placeTea() {
    const page = await openWithTea()
    await fireEvent.click(placeButton())
    await screen.findByText('ORD-2026-000123')
    // The page now has the first answers about the order and its payment.
    await screen.findByRole('button', { name: /^Pay/ })
    return page
  }

  /** A click while the button still loads does nothing in a browser. */
  async function readAgain() {
    const button = screen.getByRole('button', { name: 'Read the status again' })
    await vi.waitFor(() => expect(button.getAttribute('aria-busy')).toBeNull())
    await fireEvent.click(button)
  }

  it('shows what the API answered, and has the focus', async () => {
    await placeTea()

    const heading = screen.getByRole('heading', { name: /ORD-2026-000123/ })
    expect(document.activeElement).toBe(heading)
    expect(statusLine().textContent).toContain('Confirmed, waiting for payment')
    expect(screen.getByText(/^Dec 30, 2026, 2:05\sPM$/)).toBeTruthy()
    const cells = screen.getAllByRole('cell').map(({ textContent }) => textContent.trim())
    expect(cells).toEqual(['Tea', '2', 'USD\u00a04.00', 'USD\u00a08.00'])
    expect(screen.getByText(/^Total:/).textContent).toMatch(/USD\s8\.00$/)
    expect(await screen.findByRole('button', { name: /^Pay USD\s8\.00$/ })).toBeTruthy()
    expect(screen.queryByText(/A price changed/)).toBeNull()
  })

  it('follows the status of the API, which can change', async () => {
    let answer: Answer = ok(ORDER)
    replies[READ_ORDER] = () => answer
    await placeTea()

    for (const [status, text] of [
      [4, 'Cancelled'],
      [3, 'Paid'],
      [99, 'Unknown. Reload the page.'],
    ] as const) {
      answer = ok({ ...ORDER, status })
      await readAgain()
      await vi.waitFor(() => expect(statusLine().textContent).toContain(text))
    }

    answer = failed(404, 'The order was not found.')
    await readAgain()
    expect(await screen.findByText('The order was not found.')).toBeTruthy()
    expect(statusLine().textContent).toContain('Unknown')
  })

  it('shows the amounts of the API, also when they do not add up', async () => {
    // 2 × 4.00 is 8.00: whoever calculates here shows another amount than the API.
    const answer = {
      ...ORDER,
      totalAmount: 1234.56,
      items: [{ ...ORDER.items[0], lineTotalAmount: 7.77 }],
    }
    replies[CREATE] = () => ({ status: 201, body: answer })
    replies[READ_ORDER] = () => ok(answer)
    await placeTea()
    // The last one is the button to pay.
    expect(amounts()).toEqual(['4.00', '7.77', '1,234.56', '1,234.56'])

    replies[READ_ORDER] = () => ok({ ...answer, totalAmount: 5.05 })
    await readAgain()

    await vi.waitFor(() => expect(amounts()).toEqual(['4.00', '7.77', '5.05', '5.05']))
  })

  it('makes up no amount that the API did not send', async () => {
    const answer = {
      ...ORDER,
      totalAmount: undefined,
      items: [{ productId: 'p-tea', productName: 'Tea' }],
    }
    replies[CREATE] = () => ({ status: 201, body: answer })
    replies[READ_ORDER] = () => ok(answer)

    await placeTea()

    expect(screen.getAllByRole('cell').map(({ textContent }) => textContent.trim())).toEqual([
      'Tea',
      '',
      '',
      '',
    ])
    expect(screen.queryByText(/A price changed/)).toBeNull()
  })

  it('tells the user after the order, and only then, that a price was another one', async () => {
    const changed = {
      ...ORDER,
      totalAmount: 4.25,
      items: [{ ...ORDER.items[0], quantity: 1, unitPriceAmount: 4.25, lineTotalAmount: 4.25 }],
    }
    replies[CREATE] = () => ({ status: 201, body: changed })
    replies[READ_ORDER] = () => ok(changed)
    await openWithTea()
    expect(screen.queryByText(/A price changed/)).toBeNull()

    await fireEvent.click(placeButton())

    expect(await screen.findByText(/A price changed before we got your order/)).toBeTruthy()
    const row = within(screen.getByRole('row', { name: /Tea/ }))
    expect(row.getAllByText(/^USD\s4\.25$/)).toHaveLength(2)
    expect(row.getByText(/^USD\s4\.00$/)).toBeTruthy()
  })

  it('leads to a new, empty order', async () => {
    await placeTea()

    await fireEvent.click(screen.getByRole('button', { name: 'New order' }))

    expect(await screen.findByText('Add at least one product.')).toBeTruthy()
    expect(screen.queryByText('ORD-2026-000123')).toBeNull()
    expect(document.activeElement).toBe(screen.getByRole('heading', { level: 1 }))
  })
})

describe('without what the form needs', () => {
  it('leads a user without details to them, and shows no form', async () => {
    replies['GET /api/customers/me'] = () => failed(404, 'You are not registered.')
    await renderPage(CreateOrderPage, '/')

    const link = await screen.findByRole('link', { name: 'My details' })
    expect(link.getAttribute('href')).toBe('/my-details')
    expect(screen.queryByRole('button', { name: 'Place the order' })).toBeNull()
    expect(screen.queryByText('You are not registered.')).toBeNull()
  })

  it('says why the currencies are missing, and reads them again', async () => {
    replies['GET /api/products/currencies'] = () => failed(403, 'No.')
    await renderPage(CreateOrderPage, '/')
    await screen.findByText('No.')

    replies['GET /api/products/currencies'] = () => ok({ supported: ['USD'], default: 'USD' })
    await fireEvent.click(screen.getByRole('button', { name: 'Try again' }))

    expect(await screen.findByRole('button', { name: 'Place the order' })).toBeTruthy()
  })
})
