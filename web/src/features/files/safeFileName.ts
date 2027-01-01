/** Signs that turn the letters after them around: "photo<sign>gnp.exe" would look like "photoexe.png". */
const TURNING_SIGNS = /[\u202A-\u202E\u2066-\u2069]/g
/** What a file system or HTML reads as more than a letter. */
const SPECIAL_SIGNS = /[<>:"|?*\p{Cc}]/gu
const DOTS_AND_SPACES_AROUND = /^[.\s]+|[.\s]+$/g

/**
 * The API keeps the name of a file exactly as somebody sent it, so it can hold a path such as "../../photo.png". The website shows
 * it, and saves the file, only under what this returns: the last part, without any sign that means more than itself. A name of which
 * nothing is left becomes `nameless`.
 */
export function safeFileName(name: string, nameless: string) {
  const lastPart = name.replace(TURNING_SIGNS, '').split(/[/\\]/).at(-1) ?? ''
  const safe = lastPart.replace(SPECIAL_SIGNS, '_').replace(DOTS_AND_SPACES_AROUND, '')
  return safe || nameless
}
