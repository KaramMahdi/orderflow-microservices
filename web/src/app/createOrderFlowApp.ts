import { VueQueryPlugin } from '@tanstack/vue-query'
import { createPinia } from 'pinia'
import { createApp } from 'vue'
import { createOrderFlowI18n } from '@/shared/i18n'
import { useUnexpectedError } from '@/shared/ui/useUnexpectedError'
import { createOrderFlowVuetify } from '@/shared/ui/vuetify'
import App from './App.vue'
import { createOrderFlowRouter } from './router'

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

  app.config.errorHandler = handleUnexpectedError
  // Vue does not see these: a navigation that fails, for example because the code of a screen cannot be loaded.
  router.onError(handleUnexpectedError)

  app.use(createPinia()).use(VueQueryPlugin).use(router).use(i18n).use(createOrderFlowVuetify(i18n))

  return { app, router }
}
