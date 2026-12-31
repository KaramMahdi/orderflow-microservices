import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { config } from '@/shared/config'
import { saveFile } from './saveFile'

const { releaseAfterMs } = config.download

let saved: string[]
const createUrl = vi.fn<(content: Blob) => string>()
const releaseUrl = vi.fn<(url: string) => void>()

beforeEach(() => {
  vi.useFakeTimers()
  saved = []
  createUrl.mockReset().mockReturnValueOnce('blob:one').mockReturnValueOnce('blob:two')
  releaseUrl.mockReset()
  Object.assign(URL, { createObjectURL: createUrl, revokeObjectURL: releaseUrl })
  vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
    this: HTMLAnchorElement,
  ) {
    saved.push(`${this.href} ${this.download}`)
  })
})

afterEach(() => {
  vi.restoreAllMocks()
  vi.useRealTimers()
})

it('creates one address for each file, and releases exactly that one afterwards', () => {
  const [first, second] = [new Blob(['1']), new Blob(['2'])]
  saveFile(first, 'صورة.png')
  vi.advanceTimersByTime(releaseAfterMs / 2)
  saveFile(second, 'b.png')

  expect(createUrl.mock.calls).toEqual([[first], [second]])
  expect(saved).toEqual(['blob:one صورة.png', 'blob:two b.png'])
  expect(releaseUrl).not.toHaveBeenCalled()

  vi.advanceTimersByTime(releaseAfterMs / 2)
  expect(releaseUrl.mock.calls).toEqual([['blob:one']])

  vi.advanceTimersByTime(releaseAfterMs)
  expect(releaseUrl.mock.calls).toEqual([['blob:one'], ['blob:two']])
  expect(vi.getTimerCount()).toBe(0)
})

it('never saves under a path, and leaves nothing in the page', () => {
  saveFile(new Blob(['1']), '../../<b>.png')

  expect(saved).toEqual(['blob:one _b_.png'])
  expect(document.querySelector('a')).toBeNull()
})
