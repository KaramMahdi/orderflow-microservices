import { effectScope, nextTick, ref } from 'vue'
import { expect, it, vi } from 'vitest'
import { config } from '@/shared/config'
import { countPages, usePageCount } from './usePageCount'

const size = config.paging.defaultPageSize

it.each([
  [undefined, 0],
  [0, 0],
  [1, 1],
  [size, 1],
  [size + 1, 2],
])('%s rows are %i pages', (rows, pages) => {
  expect(countPages(rows)).toBe(pages)
})

it('leads from a page that is no longer there to the last one, but not because of old rows', async () => {
  const list = ref<{ page: number; totalCount: number }>()
  const page = ref(9)
  const goTo = vi.fn()
  const scope = effectScope()
  const pageCount = scope.run(() => usePageCount(list, page, goTo))

  // The rows of the list before. They say nothing about page 9 of this one.
  list.value = { page: 1, totalCount: size }
  await nextTick()
  expect(pageCount?.value).toBe(1)
  expect(goTo).not.toHaveBeenCalled()

  list.value = { page: 9, totalCount: 2 * size }
  await nextTick()
  expect(goTo.mock.calls).toEqual([[2]])

  // An empty list has no last page.
  list.value = { page: 9, totalCount: 0 }
  await nextTick()
  expect(goTo).toHaveBeenCalledOnce()
  scope.stop()
})
