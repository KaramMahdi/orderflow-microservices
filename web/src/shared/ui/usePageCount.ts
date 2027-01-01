import { computed, watch, type Ref } from 'vue'
import { config } from '../config'

export function countPages(rows = 0) {
  return Math.ceil(rows / config.paging.defaultPageSize)
}

/**
 * How many pages a list has. An old link can name a page that is no longer there: the last one is then opened. For a moment after a
 * change of the page, the rows are still those of another one: they say nothing about it.
 */
export function usePageCount(
  list: Ref<{ page: number; totalCount: number } | undefined>,
  page: Ref<number>,
  goTo: (page: number) => void,
) {
  const pageCount = computed(() => countPages(list.value?.totalCount))

  watch([list, page], ([shown, asked]) => {
    if (shown?.page === asked && pageCount.value > 0 && asked > pageCount.value) {
      goTo(pageCount.value)
    }
  })

  return pageCount
}
