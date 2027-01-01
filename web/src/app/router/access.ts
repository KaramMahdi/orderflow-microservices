import type { RouteMeta } from 'vue-router'
import type { SessionUser } from '@/shared/session/sessionStore'

/**
 * Whether the website shows a screen to this user, in the menu and in the guard. This is cosmetic (R-035): whoever changes
 * the code in the browser gets past it, and finds an empty screen, because the API refuses the request.
 */
export function canOpen({ isPublic, roles }: RouteMeta, user: SessionUser | undefined): boolean {
  if (isPublic) {
    return true
  }
  return user !== undefined && (!roles || roles.some((role) => user.roles.includes(role)))
}
