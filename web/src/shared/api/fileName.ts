const ENCODED_NAME = /filename\*=UTF-8''([^;]+)/i
const QUOTED_NAME = /filename="((?:\\.|[^"\\])*)"/i
const PLAIN_NAME = /filename=([^;"\s]+)/i

/** The name in a `Content-Disposition` header, or an empty text. Letters that are not Latin are only in the encoded form. */
export function readFileName(header: string | null) {
  if (!header) {
    return ''
  }
  const quoted = QUOTED_NAME.exec(header)?.[1]?.replace(/\\(.)/g, '$1')
  return decode(ENCODED_NAME.exec(header)?.[1]) ?? quoted ?? PLAIN_NAME.exec(header)?.[1] ?? ''
}

function decode(encoded: string | undefined) {
  try {
    return encoded && decodeURIComponent(encoded)
  } catch {
    // Not a correct encoding: the other form of the name is still there.
    return undefined
  }
}
