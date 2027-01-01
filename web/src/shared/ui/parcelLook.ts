const TINTS = ['primary', 'accent', 'success', 'warning'] as const
const SHAPES = ['box', 'bag', 'tin', 'pouch'] as const

/** How a product without a picture is packed: always the same way for the same name. */
export function parcelLook(name: string) {
  const sum = Array.from(name).reduce(
    (total, letter, index) => total + (letter.codePointAt(0) ?? 0) * (index + 1),
    0,
  )
  return {
    shape: SHAPES[sum % SHAPES.length],
    tint: `rgb(var(--v-theme-${TINTS[Math.floor(sum / SHAPES.length) % TINTS.length]}))`,
  }
}
