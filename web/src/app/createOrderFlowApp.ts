import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query'
import { createPinia } from 'pinia'
import { createApp, watch, watchEffect } from 'vue'
import { connectApi } from '@/shared/api/connection'
import { queryClientConfig } from '@/shared/api/queryRules'
import { createOrderFlowI18n } from '@/shared/i18n'
import { useSessionStore } from '@/shared/session/sessionStore'
import { useUnexpectedError } from '@/shared/ui/useUnexpectedError'
import { createOrderFlowVuetify } from '@/shared/ui/vuetify'
import App from './App.vue'
import { createOrderFlowRouter, toSignIn } from './router'
import { SIGN_IN_ROUTE } from './router/routes'

/** The website with everything it needs, not yet on the page. */
export function createOrderFlowApp() {
  const app = createApp(App)
  const pinia = createPinia()
  const session = useSessionStore(pinia)
  const queryClient = new QueryClient(queryClientConfig)
  const router = createOrderFlowRouter(pinia)
  const i18n = createOrderFlowI18n()
  const { show } = useUnexpectedError()

  /** The developer finds the error in the console. The user sees one general message, never the error itself. */
  function handleUnexpectedError(error: unknown) {
    console.error(error)
    show(error)
  }

  async function askToSignIn() {
    const { name, fullPath } = router.currentRoute.value
    if (name !== SIGN_IN_ROUTE) {
      await router.push(toSignIn(fullPath))
    }
  }

  watch(
    () => session.user,
    (user, userBefore) => {
      if (userBefore && user?.id !== userBefore.id) {
        // The next user of this page must not see the data of this one (ADR-0043).
        queryClient.clear()
      }
      if (!user && !router.currentRoute.value.meta.isPublic) {
        return askToSignIn()
      }
      return undefined
    },
  )

  watchEffect(() => {
    const { t } = i18n.global
    const { titleKey } = router.currentRoute.value.meta
    const app = t('app.name')
    document.title = titleKey ? t('app.pageTitle', { page: t(titleKey), app }) : app
  })

  app.config.errorHandler = handleUnexpectedError
  // Vue does not see these: a navigation that fails, for example because the code of a screen cannot be loaded.
  router.onError(handleUnexpectedError)

  connectApi({
    readLanguage: () => i18n.global.locale.value,
    readAccessToken: session.readAccessToken,
    onUnauthorized: async () => {
      await session.end()
      await askToSignIn()
    },
  })

  // Starts at once and holds up no public page.
  session.whenChecked()

  app
    .use(pinia)
    .use(VueQueryPlugin, { queryClient })
    .use(router)
    .use(i18n)
    .use(createOrderFlowVuetify(i18n))

  return { app, router }
}
