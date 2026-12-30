import type { Pinia } from 'pinia'
import { createRouter, createWebHistory } from 'vue-router'
import { config } from '@/shared/config'
import { takeReturnPath } from '@/shared/session/returnPath'
import { useSessionStore } from '@/shared/session/sessionStore'
import { canOpen } from './access'
import { announceScreen } from './announceScreen'
import { PRODUCTS_ROUTE, routes, SIGN_IN_ROUTE } from './routes'

/** The way to the sign-in page, which leads back to the page that the user wanted. */
export function toSignIn(returnTo: string) {
  return { name: SIGN_IN_ROUTE, query: { returnTo } }
}

export function createOrderFlowRouter(pinia: Pinia) {
  const session = useSessionStore(pinia)
  const router = createRouter({
    history: createWebHistory(),
    // A new screen starts at its top. A new search or page of the same screen leaves the user where they are.
    scrollBehavior: (to, from, savedPosition) =>
      savedPosition ?? (to.path === from.path ? false : { top: 0 }),
    routes: [
      ...routes,
      {
        // Keycloak sends the user here after signing in and after signing out (ADR-0040). It shows nothing itself.
        path: config.session.callbackPath,
        component: { render: () => null },
        meta: { isPublic: true },
        beforeEnter: async () => {
          await session.whenChecked()
          const returnPath = takeReturnPath()
          return session.user ? returnPath : toSignIn(returnPath)
        },
      },
    ],
  })

  // This guard is NOT a security control (R-035, ADR-0037). It saves the user from a page that cannot show anything. The API
  // checks the token and the role of every request.
  router.beforeEach(async (to) => {
    if (to.meta.isPublic || to.matched.length === 0) {
      return true
    }
    await session.whenChecked()
    if (!session.user) {
      return toSignIn(to.fullPath)
    }
    return canOpen(to.meta, session.user) || { name: PRODUCTS_ROUTE }
  })

  router.afterEach(announceScreen)

  return router
}
