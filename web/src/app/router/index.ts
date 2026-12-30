import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router'

// The screens come with the next milestones, each one loaded when it is opened. Until then the first page is empty.
const routes: RouteRecordRaw[] = [{ path: '/', component: { render: () => null } }]

export function createOrderFlowRouter() {
  return createRouter({ history: createWebHistory(), routes })
}
