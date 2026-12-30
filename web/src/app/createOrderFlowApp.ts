import { VueQueryPlugin } from '@tanstack/vue-query'
import { createPinia } from 'pinia'
import { createApp } from 'vue'
import { setAccessToken } from '@/shared/api/accessToken'
import { connectApi } from '@/shared/api/connection'
import { queryClientConfig } from '@/shared/api/queryRules'
import { createOrderFlowI18n } from '@/shared/i18n'
import { useUnexpectedError } from '@/shared/ui/useUnexpectedError'
import { createOrderFlowVuetify } from '@/shared/ui/vuetify'
import App from './App.vue'
import { createOrderFlowRouter, SIGN_IN_ROUTE } from './router'

/** The website with everything it needs, not yet on the page. */
export function createOrderFlowApp() {
  const app = createApp(App)
  const router = createOrderFlowRouter()
  const i18n = createOrderFlowI18n()
  const { show } = useUnexpectedError()

  /** The developer finds the error in the console. The user sees one general message, never the error itself. */
  function handleUnexpectedError(error: unknown) {
    console.error(error)
    show(error)
  }

  function signOut() {
    setAccessToken(undefined)
    return router.push({ name: SIGN_IN_ROUTE })
  }

  app.config.errorHandler = handleUnexpectedError
  // Vue does not see these: a navigation that fails, for example because the code of a screen cannot be loaded.
  router.onError(handleUnexpectedError)

  connectApi({
    readLanguage: () => i18n.global.locale.value,
    onUnauthorized: signOut,
  })

  app
    .use(createPinia())
    .use(VueQueryPlugin, { queryClientConfig })
    .use(router)
    .use(i18n)
    .use(createOrderFlowVuetify(i18n))

  return { app, router }
}
