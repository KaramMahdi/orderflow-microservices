import { picture, products } from './data'
import { expect, test } from './fixtures'

test('an administrator uploads the picture of a product and downloads it again', async ({
  page,
  signIn,
}) => {
  const { name } = products.redLamp
  await signIn('test-admin', '/product-image')
  await page.getByRole('combobox', { name: 'Choose a product' }).fill(name)
  await page.getByRole('option', { name }).click()
  await expect(page.getByText('This product has no files yet.')).toBeVisible()

  await page.getByLabel('New picture', { exact: true }).setInputFiles(picture)
  await page.getByRole('button', { name: 'Upload' }).click()
  // The API has scanned it with the real ClamAV.
  await expect(page.getByText('The product has its new picture.')).toBeVisible({ timeout: 40_000 })
  const row = page.getByRole('row').filter({ hasText: picture.name })
  await expect(row).toContainText('Ready')

  const started = page.waitForEvent('download')
  await row.getByRole('button', { name: `Download ${picture.name}` }).click()
  const download = await started
  expect(download.suggestedFilename()).toBe(picture.name)
  const bytes: number[] = []
  for await (const chunk of await download.createReadStream()) {
    bytes.push(...chunk)
  }
  expect(bytes).toEqual([...picture.buffer])

  // Everybody sees the picture, through the policy of nginx.
  await page.goto('/?search=red')
  await expect(page.getByAltText(`Picture of ${name}`)).toHaveJSProperty('naturalWidth', 1)
})
