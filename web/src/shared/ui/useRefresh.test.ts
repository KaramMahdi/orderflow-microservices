import { expect, it } from 'vitest'
import { useRefresh } from './useRefresh'

it('says that it works until the answer is there', async () => {
  let answer: (() => void) | undefined
  const { isRefreshing, refresh } = useRefresh(
    () => new Promise<void>((resolve) => (answer = resolve)),
  )
  expect(isRefreshing.value).toBe(false)

  const refreshed = refresh()
  expect(isRefreshing.value).toBe(true)

  answer?.()
  await refreshed
  expect(isRefreshing.value).toBe(false)
})
