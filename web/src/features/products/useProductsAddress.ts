import { computed } from 'vue'
import { useRoute, useRouter, type LocationQuery } from 'vue-router'
import { FIRST_PAGE, readPage, readText } from '@/shared/ui/pageAddress'

interface ProductsAddress {
  search: string
  page: number
  /** As it was typed: the page checks both against the lists of the API. */
  category: string
  currency: string
}

/** What the user looks at is in the address, so a refresh, "back" and a shared link keep it. */
export function useProductsAddress() {
  const route = useRoute()
  const router = useRouter()
  const { path } = route

  const address = computed<ProductsAddress>((before) =>
    // The address changes a moment before the page is closed. Without this check, it would ask for the first page again.
    before && route.path !== path ? before : readAddress(route.query),
  )

  /** Every change starts at the first page, unless it names another one. */
  function toQuery(changes: Partial<ProductsAddress>) {
    const { search, category, currency, page } = { ...address.value, page: FIRST_PAGE, ...changes }
    return {
      query: {
        ...(search && { search }),
        ...(category && { category }),
        ...(currency && { currency }),
        ...(page !== FIRST_PAGE && { page }),
      },
    }
  }

  return {
    address,
    /** "Back" leads to what the user saw before. */
    goTo: (changes: Partial<ProductsAddress>) => router.push(toQuery(changes)),
    /** For a change that is not worth a "back", such as a few more letters of a search. */
    replaceWith: (changes: Partial<ProductsAddress>) => router.replace(toQuery(changes)),
  }
}

function readAddress(query: LocationQuery): ProductsAddress {
  return {
    search: readText(query, 'search').trim(),
    page: readPage(query),
    category: readText(query, 'category'),
    currency: readText(query, 'currency'),
  }
}
