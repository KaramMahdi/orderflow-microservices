import { ErrorCode } from './generated/api.schemas'

/**
 * The codes of the backend enum `ErrorCode`, with the same names and numbers (ADR-0021). They are generated, not copied:
 * a second list by hand could differ from the API, and nobody would notice.
 */
export { ErrorCode }

const codes = new Set<unknown>(Object.values(ErrorCode))

export function isErrorCode(value: unknown): value is ErrorCode {
  return codes.has(value)
}
