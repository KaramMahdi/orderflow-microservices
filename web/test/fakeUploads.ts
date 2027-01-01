import { vi } from 'vitest'

/** Answers the uploads: they do not go through `fetch`, because only `XMLHttpRequest` tells how much is already sent. */
export function fakeUploads(answer: (url: string, options: RequestInit) => Promise<Response>) {
  let lastUpload: FakeUpload['upload'] | undefined

  class FakeUpload {
    readonly upload: { onprogress?: (event: { loaded: number; total: number }) => void } = {}
    onload?: () => void
    onerror?: () => void
    onabort?: () => void
    status = 0
    responseText = ''
    readonly #headers = new Headers()
    readonly #cancel = new AbortController()
    #answerHeaders = new Headers()
    #target = { method: '', url: '' }

    constructor() {
      lastUpload = this.upload
    }

    open(method: string, url: string | URL) {
      this.#target = { method, url: String(url) }
    }

    setRequestHeader(name: string, value: string) {
      this.#headers.set(name, value)
    }

    getAllResponseHeaders() {
      return [...this.#answerHeaders].map(([name, value]) => `${name}: ${value}\r\n`).join('')
    }

    abort() {
      this.#cancel.abort()
      this.onabort?.()
    }

    async send(body: FormData) {
      const { method, url } = this.#target
      const { signal } = this.#cancel
      try {
        const response = await answer(url, { method, headers: this.#headers, body, signal })
        this.responseText = await response.text()
        this.status = response.status
        this.#answerHeaders = response.headers
      } catch {
        if (!signal.aborted) {
          this.onerror?.()
        }
        return
      }
      if (!signal.aborted) {
        this.onload?.()
      }
    }
  }

  vi.spyOn(globalThis, 'XMLHttpRequest').mockImplementation(
    // Only the part of the real one that the HTTP layer uses.
    FakeUpload as unknown as typeof XMLHttpRequest,
  )

  return {
    /** The browser tells how many bytes of the last upload are sent. */
    progress: (loaded: number, total: number) => lastUpload?.onprogress?.({ loaded, total }),
  }
}
