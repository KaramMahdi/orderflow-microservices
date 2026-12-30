import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router'

/** Where a user goes whom the API does not know. */
export const SIGN_IN_ROUTE = 'sign-in'

const emptyPage = { render: () => null }

// The screens come with the next milestones, each one loaded when it is opened. Until then the pages are empty.
const routes: RouteRecordRaw[] = [
  { path: '/', component: emptyPage },
  { path: '/sign-in', name: SIGN_IN_ROUTE, component: emptyPage },
]

export function createOrderFlowRouter() {
  return createRouter({ history: createWebHistory(), routes })
}
