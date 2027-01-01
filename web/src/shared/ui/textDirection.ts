/**
 * The direction of a field in which the user writes in any language: that of its first letter, or "12 Main St." is shown as
 * ".Main St 12" on an Arabic page. An empty field follows the page, or its cursor would stand on the wrong side.
 */
export function textDirection(text: string | null | undefined) {
  return text ? 'auto' : undefined
}
