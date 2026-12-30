import { nextTick } from 'vue'
import { START_LOCATION, type RouteLocationNormalized } from 'vue-router'

/**
 * A change of the screen does not load a page, so a screen reader would say nothing. The focus moves to the heading of the
 * new screen, which is then read. The first screen, and a change of the search or the page, leave the focus alone.
 */
export async function announceScreen(
  to: RouteLocationNormalized,
  from: RouteLocationNormalized,
  failure?: unknown,
) {
  if (failure || from === START_LOCATION || to.path === from.path) {
    return
  }
  await nextTick()
  const heading = document.querySelector<HTMLElement>('main h1')
  if (heading) {
    // A heading takes no focus by itself. With -1 it does, but the Tab key does not stop at it.
    heading.tabIndex = -1
    heading.focus({ preventScroll: true })
  }
}
