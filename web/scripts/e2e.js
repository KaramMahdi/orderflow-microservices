// Starts a clean OrderFlow for the end-to-end tests, runs them, and removes it again with its data.
//   npm run test:e2e                     all tests
//   npm run test:e2e -- orders           only the files with this name
// It is a Compose project of its own, with its own ports, images and volumes: it never touches the system or the .env of the developer.
import { execFileSync } from 'node:child_process'
import { randomBytes } from 'node:crypto'
import { mkdirSync, writeFileSync } from 'node:fs'
import { argv, env, execPath } from 'node:process'

const PROJECT = 'orderflow-e2e'
const PORTS = { web: 5273, api: 8180, keycloak: 8181, dashboard: 8182 }
const LOG_FILE = 'test-results/containers.log'

const webOrigin = `http://localhost:${PORTS.web}`
const apiOrigin = `http://localhost:${PORTS.api}`

// New ones for every run, and nobody has to know them. The beginning satisfies the rules of SQL Server.
const newPassword = () => `Aa1-${randomBytes(24).toString('hex')}`

// Everything else comes from .env.example. A value of the environment wins over the file.
const settings = {
  SERVER_TIMEZONE: 'Asia/Amman',
  // The same as for the SQL Server of the .NET tests: the licence of the Developer edition, which is free for tests.
  SQL_ACCEPT_EULA: 'Y',
  SQL_SA_PASSWORD: newPassword(),
  SQL_APP_PASSWORD: newPassword(),
  KEYCLOAK_ADMIN_USER: 'console-admin',
  KEYCLOAK_ADMIN_PASSWORD: newPassword(),
  KEYCLOAK_DB_PASSWORD: newPassword(),
  KEYCLOAK_USER_ADMIN_SECRET: newPassword(),
  TEST_ADMIN_PASSWORD: newPassword(),
  TEST_MANAGER_PASSWORD: newPassword(),
  TEST_CUSTOMER_PASSWORD: newPassword(),

  HOST_IMAGE: 'orderflow-host:e2e',
  MIGRATOR_IMAGE: 'orderflow-migrator:e2e',
  WEB_IMAGE: 'orderflow-web:e2e',

  WEB_HTTP_PORT: PORTS.web,
  HOST_HTTP_PORT: PORTS.api,
  KEYCLOAK_HTTP_PORT: PORTS.keycloak,
  HANGFIRE_DASHBOARD_PORT: PORTS.dashboard,
  WEB_ORIGIN: webOrigin,
  WEB_CLIENT_REDIRECT_URI: `${webOrigin}/callback`,
  API_PUBLIC_URL: apiOrigin,
  API_CLIENT_REDIRECT_URI: `${apiOrigin}/swagger/oauth2-redirect.html`,
  KEYCLOAK_PUBLIC_URL: `http://localhost:${PORTS.keycloak}`,
}

const run = (program, args, options) =>
  execFileSync(program, args, { stdio: 'inherit', env: { ...env, ...settings }, ...options })

const compose = (args, options) =>
  run(
    'docker',
    [
      ...['compose', '--project-name', PROJECT, '--env-file', '../.env.example'],
      ...['--file', '../docker-compose.yml', ...args],
    ],
    options,
  )

const playwright = (...args) => run(execPath, ['node_modules/@playwright/test/cli.js', ...args])

const removeSystem = () => compose(['down', '--volumes', '--remove-orphans'])

/** The containers are gone afterwards, so their output is kept for whoever looks for the reason. */
function saveLogs() {
  const logs = compose(['logs', '--no-color', '--timestamps'], {
    stdio: ['ignore', 'pipe', 'inherit'],
    maxBuffer: Infinity,
  })
  mkdirSync('test-results', { recursive: true })
  writeFileSync(LOG_FILE, logs)
  console.error(`The output of the containers is in web/${LOG_FILE}.`)
}

// Ctrl+C ends the program that runs at the moment. This one goes on, and removes the system.
process.on('SIGINT', () => {})

try {
  playwright('install', 'chromium', '--only-shell')
  // A run that was killed can have left something.
  removeSystem()
  compose(['up', '--build', '--detach', '--wait'])
  playwright('test', ...argv.slice(2))
} catch (error) {
  console.error(error.message)
  process.exitCode = 1
  saveLogs()
} finally {
  removeSystem()
}
