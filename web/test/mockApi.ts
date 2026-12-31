import { vi } from 'vitest'

export interface Answer {
  status: number
  body: unknown
  headers?: Record<string, string>
}

/** What the API answers to "GET /api/orders", for example. A test changes the ones that it is about. */
export type Replies = Record<string, (body: unknown) => Answer | Promise<Answer>>

export const ok = (body: unknown): Answer => ({ status: 200, body })
export const failed = (code: number, message: string, headers = {}): Answer => ({
  status: code,
  body: { code, message },
  headers,
})

/** Answers instead of the API, and remembers what the page has sent. */
export function mockApi(replies: Replies) {
  const requests: { name: string; query: Record<string, string>; body: unknown }[] = []

  const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async (address, options) => {
    const { pathname, searchParams } = new URL(String(address))
    const name = `${options?.method ?? 'GET'} ${pathname}`
    const body: unknown = options?.body ? JSON.parse(String(options.body)) : undefined
    requests.push({ name, query: Object.fromEntries(searchParams), body })

    const answer = await (replies[name]?.(body) ?? failed(404, `No reply: ${name}`))
    return new Response(JSON.stringify(answer.body), {
      status: answer.status,
      headers: { 'Content-Type': 'application/json', ...answer.headers },
    })
  })

  return {
    /** The bodies of the requests with this name, oldest first. */
    sent: (name: string) =>
      requests.filter((request) => request.name === name).map(({ body }) => body),
    /** The queries of the requests with this name, oldest first. */
    asked: (name: string) =>
      requests.filter((request) => request.name === name).map(({ query }) => query),
    /** Whether the page has cancelled its last request. */
    isLastCancelled: () => fetchMock.mock.lastCall?.[1]?.signal?.aborted,
  }
}
