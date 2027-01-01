import { describe, expect, it } from 'vitest'
import { createVuetify } from 'vuetify'
import { MODES, PALETTES, themes, toThemeName } from './themes'

type Rgb = [number, number, number]

function toRgb(color: unknown): Rgb {
  const value = parseInt(String(color).slice(1), 16)
  return [value >> 16, (value >> 8) & 255, value & 255]
}

function luminance(color: Rgb) {
  const [red, green, blue] = color.map((part) => {
    const share = part / 255
    return share <= 0.04045 ? share / 12.92 : ((share + 0.055) / 1.055) ** 2.4
  }) as Rgb
  return 0.2126 * red + 0.7152 * green + 0.0722 * blue
}

function contrast(one: Rgb, other: Rgb) {
  const [dark, light] = [luminance(one), luminance(other)].sort((a, b) => a - b) as [number, number]
  return (light + 0.05) / (dark + 0.05)
}

const mix = (top: Rgb, bottom: Rgb, opacity: number) =>
  top.map((part, index) => part * opacity + (bottom[index] ?? 0) * (1 - opacity)) as Rgb

/** What the kit makes of our colours, with the ones that it adds by itself. */
const { theme } = createVuetify({ theme: { themes } })
const ALL = PALETTES.flatMap((palette) => MODES.map((mode) => toThemeName({ palette, mode })))
const STATUSES = ['error', 'success', 'warning', 'info']
const BRAND = ['primary', 'accent']

// WCAG asks for 4.5 to 1. A colour that somebody changes later is measured too.
describe.each(ALL)('the look %s', (name) => {
  const definition = theme.computedThemes.value[name]
  const read = (color: string) => toRgb(definition?.colors[color])
  const grounds = ['background', 'surface', 'surface-light']

  it('has readable text on every ground, also the paler one', () => {
    const opacity = Number(definition?.variables['medium-emphasis-opacity'])
    for (const ground of grounds) {
      expect(contrast(read('on-surface'), read(ground)), ground).toBeGreaterThan(10)
      const pale = mix(read('on-surface'), read(ground), opacity)
      expect(contrast(pale, read(ground)), ground).toBeGreaterThan(4.5)
    }
  })

  it.each([...BRAND, ...STATUSES])(
    'has %s as a readable text, and a readable text on it',
    (color) => {
      for (const ground of ['background', 'surface']) {
        expect(contrast(read(color), read(ground)), ground).toBeGreaterThan(4.5)
      }
      expect(contrast(read(`on-${color}`), read(color))).toBeGreaterThan(4.5)
    },
  )

  it('has readable text on the banner', () => {
    expect(contrast(read('on-hero'), read('hero'))).toBeGreaterThan(4.5)
  })

  it.each(STATUSES)('has a readable %s on its own pale ground', (color) => {
    const tint = mix(read(color), read('surface'), 0.12)
    expect(contrast(read(color), tint)).toBeGreaterThan(4.5)
  })
})
