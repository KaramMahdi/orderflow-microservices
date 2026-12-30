import { ApiError } from './ApiError'
import { ErrorCode } from './errorCode'

/** Our own text for every code. The type makes the build fail when the backend gets a code that is missing here. */
const MESSAGE_KEYS: Record<ErrorCode, string> = {
  [ErrorCode.BadRequest]: 'errors.badRequest',
  [ErrorCode.Unauthorized]: 'errors.unauthorized',
  [ErrorCode.Forbidden]: 'errors.forbidden',
  [ErrorCode.NotFound]: 'errors.notFound',
  [ErrorCode.MethodNotAllowed]: 'errors.methodNotAllowed',
  [ErrorCode.Conflict]: 'errors.conflict',
  [ErrorCode.UnsupportedMediaType]: 'errors.unsupportedMediaType',
  [ErrorCode.ValidationFailed]: 'errors.validationFailed',
  [ErrorCode.TooManyRequests]: 'errors.tooManyRequests',
  [ErrorCode.InternalServerError]: 'errors.internalServerError',
  [ErrorCode.ServiceUnavailable]: 'errors.serviceUnavailable',
}

/**
 * What the user reads about an error (ADR-0040): the message of the API, which is already in the right language. Our own
 * text is only for an error without a message, and for no answer at all.
 */
export function errorText(error: unknown, translate: (key: string) => string): string {
  if (!(error instanceof ApiError)) {
    return translate('errors.unexpected')
  }
  if (error.message) {
    return error.message
  }
  return translate(error.code === undefined ? 'errors.noAnswer' : MESSAGE_KEYS[error.code])
}
