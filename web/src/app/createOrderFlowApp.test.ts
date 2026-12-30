import { useQuery } from '@tanstack/vue-query'
import { fireEvent, screen, within } from '@testing-library/vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { h } from 'vue'
import { useRtl } from 'vuetify'
import { readAccessToken, setAccessToken } from '@/shared/api/accessToken'
import { getProduct } from '@/shared/api/generated/api'
import { createOrderFlowApp } from './createOrderFlowApp'

type OrderFlow = ReturnType<typeof createOrderFlowApp>

let current: OrderFlow | undefined

async function openWebsite() {
  const website = createOrderFlowApp()
  current = website
  website.app.mount(document.body.appendChild(document.createElement('div')))
  await website.router.isReady()
  return website
}

function closeWebsite() {
  current?.app.unmount()
  current = undefined
  document.body.replaceChildren()
}

beforeEach(() => history.replaceState(null, '', '/'))

afterEach(() => {
  closeWebsite()
  vi.restoreAllMocks()
})

describe('the layout', () => {
  it('has a header with the name of the system, and a place for the content', async () => {
    await openWebsite()

    expect(within(screen.getByRole('banner')).getByText('OrderFlow')).toBeTruthy()
    expect(screen.getByRole('main')).toBeTruthy()
  })

  it('shows nothing that Vue warns about', async () => {
    const warn = vi.spyOn(console, 'warn')

    await openWebsite()

    expect(warn).not.toHaveBeenCalled()
  })
})

describe('the language', () => {
  it('is English from left to right on a first visit', async () => {
    await openWebsite()

    expect(document.documentElement.lang).toBe('en')
    expect(document.documentElement.dir).toBe('ltr')
    expect(screen.getByRole('button', { name: 'العربية' })).toBeTruthy()
  })

  it('turns the page and the components of the kit to Arabic from right to left', async () => {
    const { router } = await openWebsite()
    router.addRoute({
      path: '/kit',
      component: {
        setup() {
          const { isRtl } = useRtl()
          return () => h('p', isRtl.value ? 'kit from the right' : 'kit from the left')
        },
      },
    })
    await router.push('/kit')
    expect(await screen.findByText('kit from the left')).toBeTruthy()

    await fireEvent.click(screen.getByRole('button', { name: 'العربية' }))

    expect(document.documentElement.lang).toBe('ar')
    expect(document.documentElement.dir).toBe('rtl')
    expect(document.title).toBe('OrderFlow')
    expect(screen.getByText('kit from the right')).toBeTruthy()
  })

  it('goes back to English', async () => {
    await openWebsite()

    await fireEvent.click(screen.getByRole('button', { name: 'العربية' }))
    await fireEvent.click(screen.getByRole('button', { name: 'English' }))

    expect(document.documentElement.lang).toBe('en')
    expect(document.documentElement.dir).toBe('ltr')
  })

  it('is remembered after a reload', async () => {
    await openWebsite()
    await fireEvent.click(screen.getByRole('button', { name: 'العربية' }))
    closeWebsite()

    await openWebsite()

    expect(document.documentElement.lang).toBe('ar')
    expect(document.documentElement.dir).toBe('rtl')
  })
})

describe('the data of the server', () => {
  it('can be read by every screen through TanStack Query', async () => {
    const { router } = await openWebsite()
    router.addRoute({
      path: '/reads',
      component: {
        setup() {
          const { data } = useQuery({ queryKey: ['test'], queryFn: () => 'an answer' })
          return () => h('p', data.value)
        },
      },
    })

    await router.push('/reads')

    expect(await screen.findByText('an answer')).toBeTruthy()
  })
})

describe('the API', () => {
  const answer = (status: number) =>
    new Response(JSON.stringify({ code: status, message: 'No' }), { status })

  it('is asked in the language that the user chose', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async () => answer(404))
    await openWebsite()

    await fireEvent.click(screen.getByRole('button', { name: 'العربية' }))
    await getProduct('1').catch(() => {})

    const headers = new Headers(fetchMock.mock.lastCall?.[1]?.headers)
    expect(headers.get('Accept-Language')).toBe('ar')
  })

  it('signs out a user that it does not know any more', async () => {
    setAccessToken('an-old-token')
    vi.spyOn(globalThis, 'fetch').mockImplementation(async () => answer(401))
    const { router } = await openWebsite()

    await getProduct('1').catch(() => {})

    expect(readAccessToken()).toBeUndefined()
    await vi.waitFor(() => expect(router.currentRoute.value.path).toBe('/sign-in'))
  })

  it('is not asked again for something that does not exist', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async () => answer(404))
    const { router } = await openWebsite()
    router.addRoute({
      path: '/reads',
      component: {
        setup() {
          const { isError } = useQuery({
            queryKey: ['product'],
            queryFn: ({ signal }) => getProduct('1', { signal }),
          })
          return () => h('p', isError.value ? 'failed' : 'loading')
        },
      },
    })

    await router.push('/reads')

    expect(await screen.findByText('failed')).toBeTruthy()
    expect(fetchMock).toHaveBeenCalledOnce()
  })
})

describe('an unexpected error', () => {
  const secretDetail = 'column Orders.Total is null'

  async function openFailingPage(error: unknown) {
    const log = vi.spyOn(console, 'error').mockImplementation(() => {})
    const { router } = await openWebsite()
    router.addRoute({
      path: '/fails',
      component: {
        setup() {
          throw error
        },
      },
    })
    await router.push('/fails')
    return log
  }

  it('shows one general message, without the text or the stack of the error', async () => {
    await openFailingPage(new Error(secretDetail))

    expect(await screen.findByText('Something went wrong. Please try again later.')).toBeTruthy()
    expect(document.body.textContent).not.toContain(secretDetail)
    expect(document.body.textContent).not.toContain('createOrderFlowApp.test')
    expect(screen.queryByText('Error number:', { exact: false })).toBeNull()
  })

  it('shows the correlation id when the error has one', async () => {
    const correlationId = '0199a2f4-6f0e-7c3b-9d52-3f1f5f0f7a11'

    await openFailingPage(Object.assign(new Error(secretDetail), { correlationId }))

    expect(await screen.findByText(correlationId)).toBeTruthy()
  })

  it('is written to the console for the developer', async () => {
    const error = new Error(secretDetail)

    const log = await openFailingPage(error)

    expect(log).toHaveBeenCalledWith(error)
  })

  it('changes its text and the direction with the language, while it is open', async () => {
    await openFailingPage(new Error(secretDetail))
    await screen.findByText('Something went wrong. Please try again later.')

    await fireEvent.click(screen.getByRole('button', { name: 'العربية' }))

    expect(screen.getByText('حدث خطأ غير متوقع. حاول مرة أخرى لاحقًا.')).toBeTruthy()
    expect(screen.getByRole('button', { name: 'إغلاق' })).toBeTruthy()
    expect(screen.queryByText('Something went wrong. Please try again later.')).toBeNull()
    expect(document.documentElement.dir).toBe('rtl')

    await fireEvent.click(screen.getByRole('button', { name: 'English' }))

    expect(screen.getByText('Something went wrong. Please try again later.')).toBeTruthy()
    expect(document.documentElement.dir).toBe('ltr')
  })

  it('has its message in Arabic too', async () => {
    await openWebsite()
    await fireEvent.click(screen.getByRole('button', { name: 'العربية' }))
    closeWebsite()

    await openFailingPage(new Error(secretDetail))

    expect(await screen.findByText('حدث خطأ غير متوقع. حاول مرة أخرى لاحقًا.')).toBeTruthy()
  })

  it('also shows the message when the code of a screen cannot be loaded', async () => {
    vi.spyOn(console, 'error').mockImplementation(() => {})
    const { router } = await openWebsite()
    router.addRoute({
      path: '/not-loaded',
      component: () => Promise.reject(new TypeError('Failed to fetch')),
    })

    await router.push('/not-loaded').catch(() => {})

    expect(await screen.findByText('Something went wrong. Please try again later.')).toBeTruthy()
  })

  it('leaves when the user closes the message', async () => {
    await openFailingPage(new Error(secretDetail))

    await fireEvent.click(await screen.findByRole('button', { name: 'Close' }))

    await vi.waitFor(() => {
      expect(screen.queryByText('Something went wrong. Please try again later.')).toBeNull()
    })
  })
})
