import { computed } from 'vue'
import { useSessionStore } from '@/shared/session/sessionStore'
import { canOpen } from '../router/access'
import { routes } from '../router/routes'

/**
 * The screens in the menu of this user, for the header and for the dock of a small screen.
 * NOT a security control (R-035, ADR-0037): the menu only leaves out what the role cannot use. The API refuses the request.
 */
export function useMenuItems() {
  const session = useSessionStore()

  return computed(() =>
    routes.flatMap(({ path, meta }) =>
      meta?.titleKey && !meta.isHiddenFromMenu && canOpen(meta, session.user)
        ? [{ path, titleKey: meta.titleKey, icon: meta.icon }]
        : [],
    ),
  )
}
