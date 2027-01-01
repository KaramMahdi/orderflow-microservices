import type { ThemeDefinition } from 'vuetify'
import { defaultColors } from './defaultColors'

/** The looks that the user can choose: a palette, by night or by day. */
export const PALETTES = ['blue', 'green', 'plum', 'copper', 'graphite'] as const
export const MODES = ['day', 'night'] as const

export type Palette = (typeof PALETTES)[number]
export type Mode = (typeof MODES)[number]
export interface Appearance {
  palette: Palette
  mode: Mode
}
export type ThemeName = `${Palette}-${Mode}`

const DEFAULT_APPEARANCE: Appearance = { palette: 'blue', mode: 'day' }

interface PaletteColors {
  primary: string
  accent: string
  /** What stands out a little: a chip, or the place of a missing picture. */
  raised: string
  /** The ground of the banner. It is dark by day too, so its text is always white. */
  hero: string
}

const { primary, accent, hero, ...dayColors } = defaultColors

/** The same in every palette, so that only one colour speaks. */
const BASE_COLORS: Record<Mode, Record<keyof typeof dayColors, string>> = {
  day: dayColors,
  night: {
    background: '#121418',
    surface: '#1B1E24',
    text: '#ECEEF2',
    error: '#FF9A9A',
    success: '#7FD39A',
    warning: '#F5C06F',
  },
}

// Text is written in every one of them, and on every one of them: themes.test.ts measures the contrast.
const COLORS: Record<Palette, Record<Mode, PaletteColors>> = {
  blue: {
    day: { primary, accent, raised: '#E8EEF8', hero },
    night: { primary: '#8DB4F7', accent: '#F2A774', raised: '#252C38', hero: '#1D3A6E' },
  },
  green: {
    day: { primary: '#1F6B4A', accent: '#8F5A00', raised: '#E6F0EA', hero: '#1D6446' },
    night: { primary: '#7CCBA2', accent: '#E3BE6E', raised: '#232E29', hero: '#1B4634' },
  },
  plum: {
    day: { primary: '#7A2E62', accent: '#1D6A72', raised: '#F4E9F0', hero: '#74295C' },
    night: { primary: '#E0A3CC', accent: '#82C9D1', raised: '#322730', hero: '#52264A' },
  },
  copper: {
    day: { primary: '#9A4518', accent: '#2B5F75', raised: '#F7ECE4', hero: '#96421A' },
    night: { primary: '#EBA77F', accent: '#8FC3D9', raised: '#33291F', hero: '#683419' },
  },
  graphite: {
    day: { primary: '#333A46', accent: '#B4470F', raised: '#E9EBEF', hero: '#333A46' },
    night: { primary: '#C9D0DC', accent: '#F2A774', raised: '#2A2E36', hero: '#303743' },
  },
}

export function toThemeName({ palette, mode }: Appearance): ThemeName {
  return `${palette}-${mode}`
}

export const DEFAULT_THEME = toThemeName(DEFAULT_APPEARANCE)

const APPEARANCES = new Map<string, Appearance>(
  PALETTES.flatMap((palette) => MODES.map((mode) => ({ palette, mode }))).map((appearance) => [
    toThemeName(appearance),
    appearance,
  ]),
)

export function isThemeName(name: string | null): name is ThemeName {
  return name !== null && APPEARANCES.has(name)
}

export function toAppearance(name: string): Appearance {
  return APPEARANCES.get(name) ?? DEFAULT_APPEARANCE
}

function toTheme({ palette, mode }: Appearance): ThemeDefinition {
  const { text, ...base } = BASE_COLORS[mode]
  const { raised, ...brand } = COLORS[palette][mode]
  const isNight = mode === 'night'
  const colors = { ...base, ...brand, secondary: brand.accent, info: brand.primary }

  return {
    dark: isNight,
    colors: {
      ...colors,
      'surface-light': raised,
      'surface-bright': raised,
      'surface-variant': raised,
      'on-hero': '#FFFFFF',
      'on-background': text,
      'on-surface': text,
      'on-surface-light': text,
      'on-surface-bright': text,
      'on-surface-variant': text,
      // By night the colours are light, so what is written on them is dark.
      ...Object.fromEntries(
        ['primary', 'secondary', 'accent', 'info', 'error', 'success', 'warning'].map((color) => [
          `on-${color}`,
          isNight ? base.background : base.surface,
        ]),
      ),
    },
    variables: { 'border-color': text, 'medium-emphasis-opacity': 0.72 },
  }
}

export const themes: Record<string, ThemeDefinition> = Object.fromEntries(
  [...APPEARANCES].map(([name, appearance]) => [name, toTheme(appearance)]),
)
