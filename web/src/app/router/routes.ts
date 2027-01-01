import type { RouteRecordRaw } from 'vue-router'
import { config } from '@/shared/config'
import type { Role } from '@/shared/session/roles'

declare module 'vue-router' {
  interface RouteMeta {
    /** Everybody can open it. Every other route needs a session, so a forgotten line locks a page and does not open it. */
    isPublic?: true
    /** One of these roles is needed. Without a value, every signed-in user can open it. */
    roles?: readonly Role[]
    /** The key of its name: the title of the page, and the entry in the menu. */
    titleKey?: string
    /** Its icon in the menu (icons.ts). */
    icon?: string
    /** Its name is only the title of the page. */
    isHiddenFromMenu?: true
  }
}

export const PRODUCTS_ROUTE = 'products'
export const SIGN_IN_ROUTE = 'sign-in'

const STAFF: readonly Role[] = ['Admin', 'Manager']
const CUSTOMER: readonly Role[] = ['Customer']

/**
 * The screens of ADR-0040, in the order of the menu. The roles repeat the policies of the API, here and nowhere else
 * (ADR-0037). They are NOT a security control: they only hide what a user cannot use. The API decides.
 */
export const routes: RouteRecordRaw[] = [
  {
    path: config.paths.products,
    name: PRODUCTS_ROUTE,
    component: () => import('@/features/products/ProductsPage.vue'),
    meta: { isPublic: true, titleKey: 'navigation.products', icon: '$products' },
  },
  {
    path: config.paths.createOrder,
    component: () => import('@/features/orders/CreateOrderPage.vue'),
    meta: { roles: CUSTOMER, titleKey: 'navigation.createOrder', icon: '$newOrder' },
  },
  {
    path: config.paths.myOrders,
    component: () => import('@/features/orders/MyOrdersPage.vue'),
    meta: { roles: CUSTOMER, titleKey: 'navigation.myOrders', icon: '$orders' },
  },
  {
    path: `${config.paths.myOrders}/:id`,
    component: () => import('@/features/orders/OrderDetailsPage.vue'),
    props: true,
    meta: { roles: CUSTOMER, titleKey: 'orders.details', isHiddenFromMenu: true },
  },
  {
    path: config.paths.myDetails,
    component: () => import('@/features/customers/MyDetailsPage.vue'),
    meta: { roles: CUSTOMER, titleKey: 'navigation.myDetails', icon: '$person' },
  },
  {
    path: config.paths.productImage,
    component: () => import('@/features/files/ProductImagePage.vue'),
    meta: { roles: STAFF, titleKey: 'navigation.uploadImage', icon: '$picture' },
  },
  {
    path: '/sign-in',
    name: SIGN_IN_ROUTE,
    component: () => import('@/features/auth/SignInPage.vue'),
    meta: { isPublic: true, titleKey: 'session.signIn', isHiddenFromMenu: true },
  },
]
