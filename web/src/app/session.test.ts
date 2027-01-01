import { useQuery, useQueryClient } from '@tanstack/vue-query'
import { fireEvent, screen, within } from '@testing-library/vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { h } from 'vue'
import { ApiError } from '@/shared/api/ApiError'
import { getProduct } from '@/shared/api/generated/api'
import { keycloakServer } from '../../test/fakeKeycloak'
import { createOrderFlowApp } from './createOrderFlowApp'

// The roles that the realm file gives to the test users. Everybody who registers is a customer, the staff too.
const ADMIN = { id: '1', name: 'test-admin', roles: ['offline_access', 'Customer', 'Admin'] }
const MANAGER = { id: '2', name: 'test-manager', roles: ['Customer', 'Manager'] }
const CUSTOMER = { id: '3', name: 'test-customer', roles: ['Customer'] }

const CUSTOMER_MENU = ['Products', 'New order', 'My orders', 'My details']

let current: ReturnType<typeof createOrderFlowApp> | undefined

/** Loads the page from nothing, as after a refresh or after the way back from Keycloak. */
async function openWebsite(address: string) {
  closeWebsite()
  history.replaceState(null, '', address)
  current = createOrderFlowApp()
  current.app.mount(document.body.appendChild(document.createElement('div')))
  await current.router.isReady()
  return current.router
}

function closeWebsite() {
  current?.app.unmount()
  current = undefined
  document.body.replaceChildren()
}

function readMenu() {
  return within(screen.getByRole('navigation', { hidden: true }))
    .getAllByRole('link', { hidden: true })
    .map((link) => link.textContent)
}

function answerWith(status: number) {
  const body = JSON.stringify({ code: status, message: 'A message' })
  return vi
    .spyOn(globalThis, 'fetch')
    .mockImplementation(
      async () => new Response(body, { status, headers: { 'Content-Type': 'application/json' } }),
    )
}

function sentToken(fetchMock: ReturnType<typeof answerWith>) {
  return new Headers(fetchMock.mock.lastCall?.[1]?.headers).get('Authorization')
}

function readQueryClient() {
  return current?.app.runWithContext(() => useQueryClient())
}

/** Everything in it, also what JSON leaves out: the cause of an error and the headers of a request. */
function inspect(value: unknown, seen = new Set<unknown>()): string {
  if (typeof value !== 'object' || value === null) {
    return String(value)
  }
  if (seen.has(value)) {
    return ''
  }
  seen.add(value)
  const parts =
    value instanceof Headers
      ? [...value]
      : Reflect.ownKeys(value).map((key) => Reflect.get(value, key))
  return parts.map((part) => inspect(part, seen)).join(' ')
}

const signInButton = () => screen.findByRole('button', { name: 'Sign in' })

// Keycloak answers, before the website is left for it.
beforeEach(() => {
  answerWith(200)
})

afterEach(() => {
  closeWebsite()
  vi.restoreAllMocks()
})

describe('a visitor', () => {
  it('sees the public page and is not sent to Keycloak', async () => {
    const router = await openWebsite('/')

    expect(router.currentRoute.value.path).toBe('/')
    expect(await screen.findByRole('heading', { name: 'Products' })).toBeTruthy()
    expect(readMenu()).toEqual(['Products'])
    expect(keycloakServer.login).not.toHaveBeenCalled()
    // The other way would lead every visitor through Keycloak when the browser blocks its cookies.
    expect(keycloakServer.initOptions).toMatchObject({ silentCheckSsoFallback: false })
  })

  it.each(['/orders', '/orders/new?from=menu', '/my-details', '/product-image'])(
    'has to sign in for %s, and comes back to it',
    async (page) => {
      const router = await openWebsite(page)
      expect(router.currentRoute.value.path).toBe('/sign-in')

      await fireEvent.click(await signInButton())
      await vi.waitFor(() => expect(keycloakServer.login).toHaveBeenCalledOnce())

      keycloakServer.signedIn = ADMIN
      const routerAfterwards = await openWebsite('/callback')
      expect(routerAfterwards.currentRoute.value.fullPath).toBe(page)
    },
  )

  it('can use the website while Keycloak is down', async () => {
    keycloakServer.startFails = true

    const router = await openWebsite('/')
    expect(await screen.findByRole('heading', { name: 'Products' })).toBeTruthy()

    await router.push('/orders')
    expect(await screen.findByText(/^The sign-in service did not answer/)).toBeTruthy()
  })
})

describe('the sign-in page', () => {
  it('waits until it is clear whether the user is signed in', async () => {
    await openWebsite('/sign-in')

    expect(await signInButton()).toBeTruthy()
    keycloakServer.login.mockReturnValue(new Promise(() => {}))
    await fireEvent.click(await signInButton())

    expect(await screen.findByRole('progressbar')).toBeTruthy()
    // The browser shows the page again after "back" on the page of Keycloak.
    await fireEvent(window, new Event('pageshow'))
    expect(screen.queryByRole('progressbar')).toBeNull()
  })

  it('says it when Keycloak refused, and keeps the page that the user wanted', async () => {
    sessionStorage.setItem('orderflow.returnPath', '/orders')
    keycloakServer.startFails = true

    const router = await openWebsite('/callback')

    expect(await screen.findByText('Signing in did not work. Please try again.')).toBeTruthy()
    expect(router.currentRoute.value.query).toEqual({ returnTo: '/orders' })
  })

  it.each([
    ['does not answer', () => Promise.reject(new TypeError('Failed to fetch'))],
    ['is starting', async () => new Response(null, { status: 503 })],
  ])('stays, and says it, when Keycloak %s at the click', async (_, reply) => {
    await openWebsite('/sign-in?returnTo=/orders')
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(reply)

    await fireEvent.click(await signInButton())

    expect(await screen.findByText(/^The sign-in service did not answer/)).toBeTruthy()
    expect(fetchMock.mock.lastCall?.[0]).toMatch(/^http:\/\/keycloak\.test\/realms\/orderflow\//)
    expect(keycloakServer.login).not.toHaveBeenCalled()
    await vi.waitFor(() => expect(screen.queryByRole('progressbar')).toBeNull())
  })

  it('says it when the way to Keycloak cannot start', async () => {
    keycloakServer.login.mockRejectedValue(new Error('No Web Crypto'))
    await openWebsite('/sign-in')

    await fireEvent.click(await signInButton())

    expect(await screen.findByText('Signing in did not work. Please try again.')).toBeTruthy()
  })

  it.each(['ar', 'en'])('opens Keycloak in the language %s of the website', async (language) => {
    localStorage.setItem('orderflow.language', language)
    await openWebsite('/sign-in')

    await fireEvent.click(await screen.findByRole('button', { name: /^(Sign in|تسجيل الدخول)$/ }))

    await vi.waitFor(() => expect(keycloakServer.login).toHaveBeenCalledWith({ locale: language }))
  })

  it('is in Arabic too', async () => {
    localStorage.setItem('orderflow.language', 'ar')
    keycloakServer.startFails = true

    await openWebsite('/sign-in')

    expect(await screen.findByRole('button', { name: 'تسجيل الدخول' })).toBeTruthy()
    expect(await screen.findByText(/^لم ترد خدمة تسجيل الدخول/)).toBeTruthy()
  })

  it('lets a signed-in user go on, but never to another website', async () => {
    keycloakServer.signedIn = CUSTOMER

    const router = await openWebsite('/sign-in?returnTo=/orders')
    await vi.waitFor(() => expect(router.currentRoute.value.path).toBe('/orders'))

    const other = await openWebsite('/sign-in?returnTo=//evil.example/orders')
    await vi.waitFor(() => expect(other.currentRoute.value.path).toBe('/'))
  })
})

describe('a signed-in user', () => {
  it.each([
    [ADMIN, [...CUSTOMER_MENU, 'Product image']],
    [MANAGER, [...CUSTOMER_MENU, 'Product image']],
    [CUSTOMER, CUSTOMER_MENU],
  ])('$name sees the menu of the role', async (account, menu) => {
    keycloakServer.signedIn = account

    await openWebsite('/')

    expect(await screen.findByText(account.name)).toBeTruthy()
    expect(readMenu()).toEqual(menu)
  })

  it('has the logo without its name in the header of a narrow screen', async () => {
    const header = () => within(screen.getByRole('banner'))
    await openWebsite('/')
    expect(header().getByText('OrderFlow')).toBeTruthy()

    // The kit asks for one minimum width after the other, and this screen reaches none of them.
    vi.spyOn(window, 'matchMedia').mockImplementation(
      (media) => Object.assign(new EventTarget(), { media, matches: false }) as MediaQueryList,
    )
    keycloakServer.signedIn = CUSTOMER
    await openWebsite('/')

    expect(await header().findByText(CUSTOMER.name)).toBeTruthy()
    expect(header().queryByText('OrderFlow')).toBeNull()
    expect(header().getByRole('link', { name: 'OrderFlow' })).toBeTruthy()
    expect(header().getByRole('button', { name: 'Sign out' })).toBeTruthy()
    // The menu is at the lower edge there.
    expect(readMenu()).toEqual(CUSTOMER_MENU)
    expect(header().queryByRole('navigation')).toBeNull()
  })

  it('stays on the page after a refresh', async () => {
    keycloakServer.signedIn = CUSTOMER

    const router = await openWebsite('/orders')

    expect(router.currentRoute.value.path).toBe('/orders')
    expect(await screen.findByRole('heading', { name: 'My orders' })).toBeTruthy()
  })

  it('is led to the products from a page of another role', async () => {
    keycloakServer.signedIn = CUSTOMER

    const router = await openWebsite('/product-image')

    expect(router.currentRoute.value.path).toBe('/')
  })

  it('has no token in a storage or in the state of Pinia', async () => {
    keycloakServer.signedIn = CUSTOMER
    await openWebsite('/callback')

    const fetchMock = answerWith(404)
    await getProduct('1').catch(() => {})

    expect(sentToken(fetchMock)).toMatch(/^Bearer token-/)
    expect(localStorage).toHaveLength(0)
    // Vue Router keeps the scroll positions here. The way back after the sign-in is gone.
    expect(Object.keys(sessionStorage)).toEqual(['vue-router:scroll'])
    expect(JSON.stringify(sessionStorage)).not.toContain('token-')
    const { $pinia } = current?.app.config.globalProperties ?? {}
    expect(JSON.stringify($pinia?.state.value)).toContain('test-customer')
    expect(JSON.stringify($pinia?.state.value)).not.toContain('token-')
  })

  it('has a token that goes into the header of a request, and nowhere else', async () => {
    const written = [
      vi.spyOn(Storage.prototype, 'setItem'),
      vi.spyOn(document, 'cookie', 'set'),
      vi.spyOn(history, 'pushState'),
      vi.spyOn(history, 'replaceState'),
      ...(['debug', 'log', 'info', 'warn', 'error'] as const).map((level) =>
        vi.spyOn(console, level).mockImplementation(() => {}),
      ),
    ]
    keycloakServer.signedIn = CUSTOMER
    const router = await openWebsite('/callback')
    await router.push('/orders')

    const fetchMock = answerWith(500)
    const error: unknown = await getProduct('1').catch((reason: unknown) => reason)
    current?.app.config.errorHandler?.(error, null, '')
    answerWith(401)
    await getProduct('1').catch(() => {})
    await screen.findByText(/^Your session has ended/)

    expect(sentToken(fetchMock)).toMatch(/^Bearer token-/)
    expect(JSON.stringify(fetchMock.mock.calls.map(([address]) => String(address)))).not.toMatch(
      /token-\d/,
    )
    expect(written.at(-1)).toHaveBeenCalledWith(error)
    for (const spy of written) {
      expect(inspect(spy.mock.calls)).not.toMatch(/token-\d/)
    }
  })

  it('signs out at Keycloak too, and then sees the sign-in page', async () => {
    keycloakServer.signedIn = CUSTOMER
    await openWebsite('/')
    await fireEvent.click(await screen.findByRole('button', { name: 'Sign out' }))
    expect(keycloakServer.logout).toHaveBeenCalledOnce()
    // The ID token must not be in an address.
    expect(keycloakServer.initOptions).toMatchObject({ logoutMethod: 'POST' })

    keycloakServer.signedIn = undefined
    const router = await openWebsite('/callback')

    expect(router.currentRoute.value.path).toBe('/sign-in')
    expect(screen.queryByRole('alert')).toBeNull()
  })
})

describe('signing out', () => {
  it('leaves nothing of the user in the page, which the browser can show again after "back"', async () => {
    keycloakServer.signedIn = CUSTOMER
    const router = await openWebsite('/orders')
    const queryClient = readQueryClient()
    queryClient?.setQueryData(['orders'], 'an order')
    sessionStorage.setItem('orderflow.returnPath', '/orders')

    await fireEvent.click(await screen.findByRole('button', { name: 'Sign out' }))

    await vi.waitFor(() => expect(router.currentRoute.value.path).toBe('/sign-in'))
    expect(keycloakServer.logout).toHaveBeenCalledOnce()
    expect(screen.queryByText('test-customer')).toBeNull()
    expect(readMenu()).toEqual(['Products'])
    expect(queryClient?.getQueryCache().getAll()).toEqual([])
    expect(Object.keys(sessionStorage)).not.toContain('orderflow.returnPath')
    // The user wanted this, so it is no error.
    expect(screen.queryByRole('alert')).toBeNull()

    const fetchMock = answerWith(404)
    await getProduct('1').catch(() => {})
    expect(sentToken(fetchMock)).toBeNull()
  })

  it('sends the form to Keycloak before the token for it is gone', async () => {
    keycloakServer.signedIn = CUSTOMER
    await openWebsite('/')
    const fetchMock = answerWith(404)
    // The form has the ID token in it, so it must be there when the form is sent.
    keycloakServer.logout.mockImplementation(async () => {
      await getProduct('1').catch(() => {})
    })

    await fireEvent.click(await screen.findByRole('button', { name: 'Sign out' }))

    await vi.waitFor(() => expect(screen.queryByText('test-customer')).toBeNull())
    expect(sentToken(fetchMock)).toBe('Bearer token-0')
  })
})

describe('a session that ends', () => {
  it('is renewed first when only the token is too old, and the user notices nothing', async () => {
    keycloakServer.signedIn = CUSTOMER
    const router = await openWebsite('/orders')
    keycloakServer.secondsLeft = 0
    const fetchMock = answerWith(404)

    await getProduct('1').catch(() => {})
    await getProduct('1').catch(() => {})

    // One renewal is enough for both requests. token-0 is the one of the sign-in.
    expect(sentToken(fetchMock)).toBe('Bearer token-1')
    expect(router.currentRoute.value.path).toBe('/orders')
    expect(screen.getByText('test-customer')).toBeTruthy()
  })

  it('leads to the sign-in and back when Keycloak does not renew the token', async () => {
    keycloakServer.signedIn = CUSTOMER
    const router = await openWebsite('/orders')
    const fetchMock = answerWith(401)
    keycloakServer.secondsLeft = 20
    keycloakServer.renewal = 'refused'

    await getProduct('1').catch(() => {})

    expect(sentToken(fetchMock)).toBeNull()
    expect(await screen.findByText('Your session has ended. Please sign in again.')).toBeTruthy()
    expect(router.currentRoute.value.query).toEqual({ returnTo: '/orders' })
    expect(readMenu()).toEqual(['Products'])
  })

  it('leads to the sign-in when the API refuses the token', async () => {
    keycloakServer.signedIn = CUSTOMER
    const router = await openWebsite('/orders')
    answerWith(401)

    await getProduct('1').catch(() => {})

    expect(await screen.findByText('Your session has ended. Please sign in again.')).toBeTruthy()
    expect(router.currentRoute.value.query).toEqual({ returnTo: '/orders' })
  })

  it('leaves no data for the next user', async () => {
    keycloakServer.signedIn = CUSTOMER
    const router = await openWebsite('/')
    const readSecret = vi.fn(() => 'an order')
    const component = {
      setup() {
        const { data } = useQuery({ queryKey: ['orders'], queryFn: readSecret })
        return () => h('p', data.value)
      },
    }
    router.addRoute({ path: '/reads', meta: { isPublic: true }, component })
    await router.push('/reads')
    expect(await screen.findByText('an order')).toBeTruthy()
    await router.push('/')
    answerWith(401)

    await getProduct('1').catch(() => {})
    await router.push('/reads')

    await vi.waitFor(() => expect(readSecret).toHaveBeenCalledTimes(2))
  })

  it('goes on with a token that is still good while Keycloak does not answer', async () => {
    keycloakServer.signedIn = CUSTOMER
    await openWebsite('/orders')
    const fetchMock = answerWith(404)
    keycloakServer.secondsLeft = 20
    keycloakServer.renewal = 'no answer'

    await getProduct('1').catch(() => {})
    expect(sentToken(fetchMock)).toBe('Bearer token-0')

    keycloakServer.secondsLeft = 0
    await expect(getProduct('1')).rejects.toBeInstanceOf(ApiError)
    // The screen behind it reads too.
    const productReads = fetchMock.mock.calls.filter(([url]) => String(url).includes('/products/1'))
    expect(productReads).toHaveLength(1)
    expect(screen.getByText('test-customer')).toBeTruthy()
  })
})
