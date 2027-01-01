import { cleanup } from '@testing-library/vue'
import { afterEach, vi } from 'vitest'
import { resetKeycloakServer } from './fakeKeycloak'

vi.mock('keycloak-js', () => import('./fakeKeycloak'))
resetKeycloakServer()

// jsdom has no layout, so it has none of these. Vuetify asks for them when a component is mounted.
vi.stubGlobal(
  'ResizeObserver',
  class {
    observe() {}
    unobserve() {}
    disconnect() {}
  },
)
vi.stubGlobal('visualViewport', new EventTarget())
vi.stubGlobal('scrollTo', () => {})

afterEach(() => {
  cleanup()
  localStorage.clear()
  sessionStorage.clear()
  resetKeycloakServer()
})
