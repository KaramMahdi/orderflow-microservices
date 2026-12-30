import { computed } from 'vue'
import { useRoute, useRouter, type LocationQuery } from 'vue-router'

interface ProductsAddress {
  search: string
  page: number
  /** As it was typed: the page checks both against the lists of the API. */
  category: string
  currency: string
}

const FIRST_PAGE = 1
// At most nine digits: a larger number does not fit into the page number of the API.
const PAGE_NUMBER = /^[1-9]\d{0,8}$/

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
  const page = readText(query, 'page')
  return {
    search: readText(query, 'search').trim(),
    page: PAGE_NUMBER.test(page) ? Number(page) : FIRST_PAGE,
    category: readText(query, 'category'),
    currency: readText(query, 'currency'),
  }
}

/** Anybody can type an address: a name can be there twice, or without a value. */
function readText(query: LocationQuery, name: keyof ProductsAddress) {
  return [query[name]].flat()[0] ?? ''
}
