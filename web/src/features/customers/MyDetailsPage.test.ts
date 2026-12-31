import { fireEvent, screen } from '@testing-library/vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { failed, mockApi, ok, type Replies } from '../../../test/mockApi'
import { renderPage } from '../../../test/renderPage'
import MyDetailsPage from './MyDetailsPage.vue'

const ADDRESS = { street: '1 Main St', city: 'Amman', postalCode: null, countryCode: 'JO' }
const CUSTOMER = { id: 'c-1', name: 'Karam', email: 'karam@example.com', address: ADDRESS }

const READ = 'GET /api/customers/me'
const REGISTER = 'POST /api/customers'
const UPDATE = 'PUT /api/customers/me'

let replies: Replies
let api: ReturnType<typeof mockApi>

const field = (name: string) => screen.getByRole('textbox', { name })
const type = (name: string, text: string) => fireEvent.update(field(name), text)

async function fillIn() {
  await type('Name', 'Karam')
  await type('Email', 'karam@example.com')
  await type('Street and building', '1 Main St')
  await type('City', 'Amman')
  await type('Country code', 'jo')
}

beforeEach(() => {
  replies = {
    [READ]: () => failed(404, 'You are not registered as a customer yet.'),
    [REGISTER]: () => ({ status: 201, body: CUSTOMER }),
    [UPDATE]: (body) => ok({ id: CUSTOMER.id, ...Object(body) }),
  }
  api = mockApi(replies)
})

afterEach(() => vi.restoreAllMocks())

describe('a user without details', () => {
  it('registers, and can then order or change them', async () => {
    await renderPage(MyDetailsPage, '/')
    expect(await screen.findByText(/We need your details once/)).toBeTruthy()
    expect(screen.queryByText(/You are not registered/)).toBeNull()

    await fillIn()
    await fireEvent.click(screen.getByRole('button', { name: 'Save and continue' }))

    expect(await screen.findByText('Your details are saved.')).toBeTruthy()
    expect(screen.getByRole('link', { name: 'New order' }).getAttribute('href')).toBe('/orders/new')
    expect(api.sent(REGISTER)).toEqual([
      {
        name: 'Karam',
        email: 'karam@example.com',
        address: { street: '1 Main St', city: 'Amman', postalCode: '', countryCode: 'jo' },
      },
    ])

    await fireEvent.click(await screen.findByRole('button', { name: 'Save the changes' }))
    await vi.waitFor(() => expect(api.sent(UPDATE)).toHaveLength(1))
    expect(api.sent(REGISTER)).toHaveLength(1)
  })

  it('sends nothing while a field is missing or wrong, and goes to the first one', async () => {
    await renderPage(MyDetailsPage, '/')
    await screen.findByRole('button', { name: 'Save and continue' })
    await fillIn()
    await type('City', '  ')
    await type('Country code', 'JOR')

    await fireEvent.click(screen.getByRole('button', { name: 'Save and continue' }))

    expect(await screen.findByText('Please fill in this field.')).toBeTruthy()
    expect(screen.getByText('The code has two Latin letters, for example JO.')).toBeTruthy()
    await vi.waitFor(() => expect(document.activeElement).toBe(field('City')))
    expect(api.sent(REGISTER)).toEqual([])
  })

  it('is registered once by a double click', async () => {
    await renderPage(MyDetailsPage, '/')
    const button = await screen.findByRole('button', { name: 'Save and continue' })
    await fillIn()

    fireEvent.click(button)
    fireEvent.click(button)

    await screen.findByText('Your details are saved.')
    expect(api.sent(REGISTER)).toHaveLength(1)
  })
})

describe('a customer', () => {
  beforeEach(() => {
    replies[READ] = () => ok(CUSTOMER)
  })

  it('sees the details and changes them', async () => {
    await renderPage(MyDetailsPage, '/')
    await screen.findByRole('button', { name: 'Save the changes' })
    expect(['Name', 'Email', 'City'].map((name) => field(name))).toEqual([
      expect.objectContaining({ value: 'Karam' }),
      expect.objectContaining({ value: 'karam@example.com' }),
      expect.objectContaining({ value: 'Amman' }),
    ])

    await type('City', 'Irbid')
    await fireEvent.click(screen.getByRole('button', { name: 'Save the changes' }))

    expect(await screen.findByText('Your details are saved.')).toBeTruthy()
    expect(api.sent(UPDATE)).toEqual([
      { name: 'Karam', email: 'karam@example.com', address: { ...ADDRESS, city: 'Irbid' } },
    ])
  })

  it('reads the message of the API when the email belongs to somebody else', async () => {
    replies[UPDATE] = () => failed(409, "The email address 'a@example.com' is already registered.")
    await renderPage(MyDetailsPage, '/')
    await screen.findByRole('button', { name: 'Save the changes' })

    await type('Email', 'a@example.com')
    await fireEvent.click(screen.getByRole('button', { name: 'Save the changes' }))

    expect(await screen.findByText(/a@example.com' is already registered/)).toBeTruthy()
    expect(screen.queryByText('Your details are saved.')).toBeNull()
    expect(field('Email')).toHaveProperty('value', 'a@example.com')
  })

  it('keeps what was typed when the language changes', async () => {
    const { i18n } = await renderPage(MyDetailsPage, '/')
    await screen.findByRole('button', { name: 'Save the changes' })
    await type('City', 'Irbid')

    i18n.global.locale.value = 'ar'

    await vi.waitFor(() => expect(api.asked(READ)).toHaveLength(2))
    expect(await screen.findByRole('button', { name: 'حفظ التعديلات' })).toBeTruthy()
    expect(field('المدينة')).toHaveProperty('value', 'Irbid')
  })

  it('keeps the order of the characters in the fields of the other direction', async () => {
    await renderPage(MyDetailsPage, '/')
    await screen.findByRole('button', { name: 'Save the changes' })
    // An empty field follows the page, or its cursor would stand on the wrong side.
    expect(field('Postal code (optional)')).toHaveProperty('dir', '')

    await type('Postal code (optional)', '123 45')

    // Without it, an Arabic page shows "123 45" as "45 123", and "karam@" during the typing as "@karam".
    expect(field('Postal code (optional)')).toHaveProperty('dir', 'auto')
    expect(field('Email')).toHaveProperty('dir', 'auto')
  })

  it('sees the name of the country', async () => {
    await renderPage(MyDetailsPage, '/')
    expect(await screen.findByText('Jordan')).toBeTruthy()

    await type('Country code', 'ae')

    expect(await screen.findByText('United Arab Emirates')).toBeTruthy()
  })
})

it('says why the details cannot be read, and reads them again', async () => {
  replies[READ] = () => failed(403, 'You are not allowed to do this.')
  await renderPage(MyDetailsPage, '/')
  await screen.findByText('You are not allowed to do this.')
  expect(screen.queryByRole('button', { name: /Save/ })).toBeNull()

  replies[READ] = () => ok(CUSTOMER)
  await fireEvent.click(screen.getByRole('button', { name: 'Try again' }))

  expect(await screen.findByRole('button', { name: 'Save the changes' })).toBeTruthy()
})
