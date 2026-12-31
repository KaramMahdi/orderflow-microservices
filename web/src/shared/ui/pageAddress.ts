import type { LocationQuery } from 'vue-router'

export const FIRST_PAGE = 1
// At most nine digits: a larger number does not fit into the page number of the API.
const PAGE_NUMBER = /^[1-9]\d{0,8}$/

/** Anybody can type an address: a name can be there twice, or without a value. */
export function readText(query: LocationQuery, name: string) {
  return [query[name]].flat()[0] ?? ''
}

/** The page of a list that the address asks for. */
export function readPage(query: LocationQuery) {
  const page = readText(query, 'page')
  return PAGE_NUMBER.test(page) ? Number(page) : FIRST_PAGE
}
