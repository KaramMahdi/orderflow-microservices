import { expect, fillSignIn, test } from './fixtures'

test('a customer signs in, stays signed in after a reload, and signs out', async ({
  page,
  signIn,
}) => {
  await signIn('test-customer', '/orders')
  const header = page.getByRole('banner')

  await expect(page.getByRole('heading', { name: 'My orders' })).toBeVisible()
  await expect(header.getByText('test-customer')).toBeVisible()

  await page.reload()
  await expect(page).toHaveURL('/orders')
  await expect(header.getByText('test-customer')).toBeVisible()

  await header.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible()
  await expect(header.getByText('test-customer')).toBeHidden()

  // The session at Keycloak is over too: it asks for the password again.
  await page.goto('/orders')
  await page.getByRole('main').getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByLabel('Password', { exact: true })).toBeVisible()
})

test('a wrong password does not sign in', async ({ page }) => {
  await page.goto('/orders')
  await page.getByRole('main').getByRole('button', { name: 'Sign in' }).click()
  await fillSignIn(page, 'test-customer', 'not-the-password')
  await page.getByRole('button', { name: 'Sign In' }).click()

  await expect(page.getByText('Invalid username or password.')).toBeVisible()
  await page.goto('/orders')
  await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible()
})

test('the token is nowhere in the browser where a script could find it later', async ({
  page,
  signIn,
}) => {
  await signIn('test-customer', '/orders')
  await expect(page.getByRole('banner').getByText('test-customer')).toBeVisible()

  const stored = await page.evaluate(() =>
    JSON.stringify([{ ...localStorage }, { ...sessionStorage }, document.cookie, location.href]),
  )
  // Every JWT starts like this.
  expect(stored).not.toContain('eyJ')
})
