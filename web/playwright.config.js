// The end-to-end tests. They need the running system: `npm run test:e2e` starts it, runs them and stops it (scripts/e2e.js).
import { env } from 'node:process'
import { defineConfig, devices } from '@playwright/test'

function read(name) {
  const value = env[name]
  if (!value) {
    throw new Error(`${name} is not set. Start the tests with: npm run test:e2e`)
  }
  return value
}

export default defineConfig({
  testDir: 'e2e',
  outputDir: 'test-results',
  forbidOnly: Boolean(env.CI),
  // One after the other: the tests share one database, and the limits of the API count for each user.
  workers: 1,
  // A test that passes only the second time has found something.
  retries: 0,
  reporter: 'list',
  timeout: 60_000,
  // The first page waits for the answer of Keycloak, which the website allows five seconds.
  expect: { timeout: 10_000 },
  use: {
    ...devices['Desktop Chrome'],
    baseURL: read('WEB_ORIGIN'),
    apiOrigin: read('API_PUBLIC_URL'),
    passwords: {
      'test-admin': read('TEST_ADMIN_PASSWORD'),
      'test-manager': read('TEST_MANAGER_PASSWORD'),
      'test-customer': read('TEST_CUSTOMER_PASSWORD'),
    },
    screenshot: 'only-on-failure',
    trace: 'retain-on-failure',
  },
  projects: [
    { name: 'data', testMatch: '*.setup.ts' },
    { name: 'chromium', testMatch: '*.e2e.ts', dependencies: ['data'] },
  ],
})
