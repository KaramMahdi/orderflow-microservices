import { onlineManager, QueryClient, VueQueryPlugin } from '@tanstack/vue-query'
import { render } from '@testing-library/vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from './ApiError'
import { ErrorCode } from './errorCode'
import { queryClientConfig } from './queryRules'
import { useChange } from './useChange'

const send = vi.fn<(input: string) => Promise<string>>()
const onSuccess = vi.fn<(result: string) => void>()
const onFailure = vi.fn<() => void>()

/** A component that uses the change, because it needs the plugin and an end. */
function mountChange() {
  let change: ReturnType<typeof useChange<string, string>> | undefined
  const { unmount } = render(
    {
      setup() {
        change = useChange({ name: 'test', send, onSuccess, onFailure })
        return () => null
      },
    },
    {
      global: { plugins: [[VueQueryPlugin, { queryClient: new QueryClient(queryClientConfig) }]] },
    },
  )
  if (!change) {
    throw new Error('The component was not set up.')
  }
  return { ...change, unmount }
}

const tooMany = (retryAfterSeconds?: number) =>
  new ApiError({ code: ErrorCode.TooManyRequests, message: 'Wait.', retryAfterSeconds })
const settle = () => vi.advanceTimersByTimeAsync(10)

describe('a change', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    send.mockReset().mockResolvedValue('done')
    onSuccess.mockReset()
    onFailure.mockReset()
  })

  afterEach(() => {
    onlineManager.setOnline(true)
    vi.useRealTimers()
  })

  it('is sent once by a double click, and again after the answer', async () => {
    const { run, data, isSuccess } = mountChange()

    run('first')
    run('second')
    await settle()
    expect(send.mock.calls).toEqual([['first']])
    expect([data.value, isSuccess.value]).toEqual(['done', true])

    run('third')
    await settle()
    expect(send.mock.calls).toEqual([['first'], ['third']])
  })

  it('waits for the time of a 429, and then forgets the error', async () => {
    send.mockRejectedValueOnce(tooMany(3))
    const { run, error, secondsLeft } = mountChange()
    run('first')
    await settle()
    expect([error.value?.message, secondsLeft.value]).toEqual(['Wait.', 3])

    run('too early')
    await settle()
    expect(send).toHaveBeenCalledTimes(1)

    await vi.advanceTimersByTimeAsync(3_000)
    expect([error.value, secondsLeft.value]).toEqual([null, 0])
    run('again')
    await settle()
    expect(send).toHaveBeenLastCalledWith('again')
  })

  it.each([
    ['a 429 without a time', tooMany()],
    ['another error', new ApiError({ code: ErrorCode.Conflict, message: 'No.' })],
    ['no answer', new ApiError({})],
  ])('can be sent again at once after %s, but never by itself', async (_, failure) => {
    send.mockRejectedValueOnce(failure)
    const { run, error, secondsLeft } = mountChange()
    run('first')
    await vi.advanceTimersByTimeAsync(60_000)
    expect([error.value, secondsLeft.value]).toEqual([failure, 0])
    expect(send).toHaveBeenCalledTimes(1)

    run('again')
    await settle()
    expect(send).toHaveBeenCalledTimes(2)
  })

  it('fails at once without a network, and is not kept for later', async () => {
    onlineManager.setOnline(false)
    send.mockRejectedValue(new ApiError({}))
    const { run, error } = mountChange()

    run('first')
    await settle()

    expect(send).toHaveBeenCalledTimes(1)
    expect(error.value).toBeInstanceOf(ApiError)
  })

  it('updates the cache when the user has left, and starts no countdown', async () => {
    const { run, unmount } = mountChange()
    run('first')
    unmount()
    await settle()
    expect(onSuccess).toHaveBeenCalledExactlyOnceWith('done')

    send.mockRejectedValueOnce(tooMany(3))
    const second = mountChange()
    second.run('first')
    second.unmount()
    await settle()
    expect(second.secondsLeft.value).toBe(0)
    expect(onFailure).toHaveBeenCalledOnce()
  })
})
