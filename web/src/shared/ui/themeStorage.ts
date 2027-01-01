import { config } from '@/shared/config'
import { DEFAULT_THEME, isThemeName, type ThemeName } from './themes'

// A browser that blocks the storage throws at every access. The website then works without a remembered look.

export function readStoredTheme(): ThemeName {
  try {
    const stored = localStorage.getItem(config.themeStorageKey)
    return isThemeName(stored) ? stored : DEFAULT_THEME
  } catch {
    return DEFAULT_THEME
  }
}

export function storeTheme(name: ThemeName): void {
  try {
    localStorage.setItem(config.themeStorageKey, name)
  } catch {
    // The choice holds until the page is closed.
  }
}
