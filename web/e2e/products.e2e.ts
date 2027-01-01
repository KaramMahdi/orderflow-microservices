import { CATEGORY, products } from './data'
import { expect, test } from './fixtures'

test('a visitor searches for a product without signing in', async ({ page }) => {
  await page.goto('/')
  await expect(page.getByText('Number of products: 4')).toBeVisible()
  await expect(page.getByText(CATEGORY)).toBeVisible()

  await page.getByLabel('Search for a product').fill('blue')
  await expect(page.getByText('Number of products: 2')).toBeVisible()
  await expect(page.getByRole('heading', { name: products.blueLamp.name })).toBeVisible()
  await expect(page.getByRole('heading', { name: products.blueLantern.name })).toBeVisible()
  await expect(page.getByRole('heading', { name: products.redLamp.name })).toBeHidden()
  await expect(page.getByText('USD 25.50')).toBeVisible()

  // The search is a part of the address, so a reload and a link keep it.
  await page.reload()
  await expect(page.getByLabel('Search for a product')).toHaveValue('blue')
  await expect(page.getByText('Number of products: 2')).toBeVisible()
})

test('a search without a result says so', async ({ page }) => {
  await page.goto('/')
  await page.getByLabel('Search for a product').fill('zebra')

  await expect(page.getByText('No product was found')).toBeVisible()
  await expect(page.getByText('No name starts with “zebra”.')).toBeVisible()
})
