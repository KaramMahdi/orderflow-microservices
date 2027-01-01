import { computed } from 'vue'
import { useRoute, type LocationQuery } from 'vue-router'

/**
 * What a page keeps in its address. The address changes a moment before the page is closed: without the check, the page would ask the API
 * for something else just then.
 */
export function useAddressValue<T>(read: (query: LocationQuery) => T) {
  const route = useRoute()
  const { path } = route

  return computed<T>((before) =>
    before !== undefined && route.path !== path ? before : read(route.query),
  )
}
