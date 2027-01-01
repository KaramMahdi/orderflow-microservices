interface FormResult {
  valid: boolean
  errors: { id: number | string }[]
}

/** True when every field is right. Otherwise the focus moves to the first wrong one, whose message is then read. */
export async function isFormValid(check: Promise<FormResult>) {
  const { valid, errors } = await check
  // The kit lists the fields in the order in which they were made, which is not always the one on the screen.
  errors
    .flatMap(({ id }) => document.getElementById(String(id)) ?? [])
    .sort((a, b) => (a.compareDocumentPosition(b) & Node.DOCUMENT_POSITION_FOLLOWING ? -1 : 1))[0]
    ?.focus()
  return valid
}
