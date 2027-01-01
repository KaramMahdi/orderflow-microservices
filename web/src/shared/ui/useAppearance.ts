import { computed } from 'vue'
import { useTheme } from 'vuetify'
import { toAppearance, toThemeName, type Appearance } from './themes'
import { storeTheme } from './themeStorage'

/** The look that the user has chosen. The kit holds the theme, so there is no second copy in a store. */
export function useAppearance() {
  const theme = useTheme()
  const appearance = computed(() => toAppearance(theme.global.name.value))

  function changeAppearance(change: Partial<Appearance>) {
    const name = toThemeName({ ...appearance.value, ...change })
    storeTheme(name)
    // Without the transition of the kit: it writes a style that the Content-Security-Policy does not let in.
    void theme.change(name, false)
  }

  return { appearance, changeAppearance }
}
