import type { Page } from '@playwright/test'
import { address, products } from './data'
import { expect, test } from './fixtures'

async function addProduct(page: Page, name: string) {
  await page.getByRole('combobox', { name: 'Add a product' }).fill(name)
  await page.getByRole('option', { name }).click()
  await expect(page.getByRole('listitem').filter({ hasText: name })).toBeVisible()
}

const placeButton = (page: Page) => page.getByRole('button', { name: 'Place the order' })
const placedMessage = (page: Page) => page.getByRole('heading', { name: 'We have your order' })

test('a new customer registers and places an order', async ({ page, signIn }) => {
  await signIn('test-customer', '/orders/new')
  await expect(page.getByText('We do not know you yet')).toBeVisible()
  await page.getByRole('main').getByRole('link', { name: 'My details' }).click()

  await page.getByLabel('Name').fill('Test Customer')
  await page.getByLabel('Email').fill('test-customer@example.com')
  await page.getByLabel('Street and building').fill(address.street)
  await page.getByLabel('City').fill(address.city)
  await page.getByLabel('Postal code (optional)').fill(address.postalCode)
  await page.getByLabel('Country code').fill(address.countryCode)
  await page.getByRole('button', { name: 'Save and continue' }).click()
  await expect(page.getByText('Your details are saved.')).toBeVisible()

  await page.getByRole('navigation').getByRole('link', { name: 'New order' }).click()
  // The address of the customer is already there.
  await expect(page.getByLabel('Street and building')).toHaveValue(address.street)
  await addProduct(page, products.blueLamp.name)
  await page.getByRole('textbox', { name: `Quantity ${products.blueLamp.name}` }).fill('2')
  await placeButton(page).click()

  await expect(placedMessage(page)).toBeVisible()
  await expect(page.getByText('Total: USD 51.00')).toBeVisible()
  const number = await page
    .getByText(/^ORD-\d{4}-\d{6}$/)
    .first()
    .innerText()

  await page.getByRole('navigation').getByRole('link', { name: 'My orders' }).click()
  const row = page.getByRole('row').filter({ hasText: number })
  await expect(row).toContainText('USD 51.00')
})

test('a second order within a minute waits for the end of the countdown', async ({
  page,
  signIn,
}) => {
  // The real limit: one order per minute and user (ADR-0002).
  test.setTimeout(150_000)
  await signIn('test-manager', '/orders/new')
  await addProduct(page, products.blueLamp.name)
  await placeButton(page).click()
  await expect(placedMessage(page)).toBeVisible()

  await page.getByRole('main').getByRole('button', { name: 'New order' }).click()
  await addProduct(page, products.redLamp.name)
  await placeButton(page).click()

  await expect(page.getByText('You sent too many requests.')).toBeVisible()
  await expect(placeButton(page)).toBeDisabled()
  const timer = page.getByRole('timer')
  const readSeconds = async () => Number((await timer.innerText()).match(/\d+$/)?.[0])
  const first = await readSeconds()
  expect(first).toBeGreaterThan(0)
  expect(first).toBeLessThanOrEqual(60)
  await expect.poll(readSeconds).toBeLessThan(first)

  // The seconds are the true ones: when they are over, the API takes the same order.
  await expect(timer).toBeHidden({ timeout: 65_000 })
  await expect(placeButton(page)).toBeEnabled()
  await placeButton(page).click()
  await expect(placedMessage(page)).toBeVisible()

  // The refused one left nothing behind.
  await page.getByRole('navigation').getByRole('link', { name: 'My orders' }).click()
  await expect(page.getByRole('link', { name: /^ORD-/ })).toHaveCount(2)
})
