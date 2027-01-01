import { test as base, expect, type Page } from '@playwright/test'

/** The users of the realm file, one for each role (ADR-0025). */
export type User = 'test-admin' | 'test-manager' | 'test-customer'

interface Options {
  /** New ones for every run (scripts/e2e.js). */
  passwords: Record<User, string>
  apiOrigin: string
}

interface Helpers {
  /** Opens a private page, signs in on the page of Keycloak, and waits until the website shows the page. */
  signIn: (user: User, path: string) => Promise<void>
  problems: string[]
}

export const test = base.extend<Options & Helpers>({
  passwords: [{ 'test-admin': '', 'test-manager': '', 'test-customer': '' }, { option: true }],
  apiOrigin: ['', { option: true }],

  signIn: async ({ page, passwords }, use) => {
    await use(async (user, path) => {
      await page.goto(path)
      await page.getByRole('main').getByRole('button', { name: 'Sign in' }).click()
      await fillSignIn(page, user, passwords[user])
      await page.getByRole('button', { name: 'Sign In' }).click()
      await expect(page).toHaveURL(path)
    })
  },

  // For every test: the strict policy of nginx blocks nothing of the website, and no error is left uncaught.
  problems: [
    async ({ page }, use) => {
      const problems: string[] = []
      page.on('pageerror', (error) => problems.push(String(error)))
      page.on('console', (message) => {
        if (message.type() === 'error' && message.text().includes('Content Security Policy')) {
          problems.push(message.text())
        }
      })
      await use(problems)
      expect(problems).toEqual([])
    },
    { auto: true },
  ],
})

export async function fillSignIn(page: Page, user: User, password: string) {
  await page.getByLabel('Username or email').fill(user)
  await page.getByLabel('Password', { exact: true }).fill(password)
}

export { expect }
