import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query'
import { render } from '@testing-library/vue'
import { h, type Component } from 'vue'
import { createMemoryHistory, createRouter, RouterView } from 'vue-router'
import { VApp } from 'vuetify/components/VApp'
import { connectApi } from '@/shared/api/connection'
import { queryClientConfig } from '@/shared/api/queryRules'
import { createOrderFlowI18n } from '@/shared/i18n'
import { createOrderFlowVuetify } from '@/shared/ui/vuetify'

/** Opens one page of a feature at an address, with everything that the website gives it, but without its frame. */
export async function renderPage(page: Component, address: string, props = {}) {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', component: page, props },
      { path: '/other', component: { render: () => h('p', 'another page') } },
    ],
  })
  await router.push(address)

  const i18n = createOrderFlowI18n()
  connectApi({
    readLanguage: () => i18n.global.locale.value,
    readAccessToken: async () => undefined,
    onUnauthorized: async () => {},
  })

  render(
    { render: () => h(VApp, () => h(RouterView)) },
    {
      global: {
        plugins: [
          router,
          i18n,
          createOrderFlowVuetify(i18n),
          [VueQueryPlugin, { queryClient: new QueryClient(queryClientConfig) }],
        ],
      },
    },
  )

  return { router, i18n }
}
