import { ref } from 'vue'

/** For a button that reads again. It shows that it works, and the reads in the background do not. */
export function useRefresh(read: () => Promise<unknown>) {
  const isRefreshing = ref(false)

  async function refresh() {
    isRefreshing.value = true
    await read()
    isRefreshing.value = false
  }

  return { isRefreshing, refresh }
}
