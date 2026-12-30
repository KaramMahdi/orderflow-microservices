<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { VList, VListItem } from 'vuetify/components/VList'
import { VNavigationDrawer } from 'vuetify/components/VNavigationDrawer'
import { useSessionStore } from '@/shared/session/sessionStore'
import { canOpen } from '../router/access'
import { routes } from '../router/routes'

/** Null: the drawer decides, open on a wide screen and closed on a narrow one. */
const isOpen = defineModel<boolean | null>({ required: true })

const { t } = useI18n()
const session = useSessionStore()

// NOT a security control (R-035, ADR-0037): the menu only leaves out what the role cannot use. The API refuses the request.
const items = computed(() =>
  routes.flatMap(({ path, meta }) =>
    meta?.titleKey && canOpen(meta, session.user) ? [{ path, titleKey: meta.titleKey }] : [],
  ),
)
</script>

<template>
  <VNavigationDrawer v-model="isOpen" :aria-label="t('navigation.label')">
    <VList>
      <VListItem
        v-for="{ path, titleKey } in items"
        :key="path"
        :to="path"
        :title="t(titleKey)"
        exact
      />
    </VList>
  </VNavigationDrawer>
</template>
