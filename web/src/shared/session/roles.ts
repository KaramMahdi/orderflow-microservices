/** The roles of the backend class `RoleNames`. The token can also have roles of Keycloak itself; those are not ours. */
const ROLES = ['Admin', 'Manager', 'Customer'] as const

export type Role = (typeof ROLES)[number]

/** The claim `roles` of the token, whatever it holds. */
export function readRoles(claim: unknown): Role[] {
  return Array.isArray(claim) ? ROLES.filter((role) => claim.includes(role)) : []
}
