import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router'
import { useUserStore } from '@/shared/stores'
import { storeToRefs } from 'pinia'
const AuthPage = () => import('@/pages/AuthPage.vue')
const LoginBlock = () => import('@/modules/auth/components/LoginBlock.vue')
const RegisterBlock = () => import('@/modules/auth/components/RegisterBlock.vue')
const DashboardPage = () => import('@/pages/DashboardPage.vue')
const FacilitiesPage = () => import('@/pages/FacilitiesPage.vue')
const NewFacilityPage = () => import('@/pages/NewFacilityPage.vue')
const FacilityPage = () => import('@/pages/FacilityPage.vue')
const FacilityInfo = () => import('@/modules/facility/components/FacilityInfo.vue')
const FacilityChats = () => import('@/modules/chat/components/FacilityChats.vue')
const FacilityRepairRequests = () =>
  import('@/modules/repair-requests/components/FacilityRepairRequests.vue')
const FacilityDocuments = () => import('@/modules/documents/components/FacilityDocuments.vue')
const FacilityTransactions = () =>
  import('@/modules/transactions/components/FacilityTransactions.vue')

const routes: RouteRecordRaw[] = [
  {
    path: '/',
    component: DashboardPage,
    name: 'dashboard',
  },
  {
    path: '/auth',
    component: AuthPage,
    children: [
      {
        path: 'register',
        component: RegisterBlock,
        name: 'register',
      },
      {
        path: 'login',
        component: LoginBlock,
        name: 'login',
      },
    ],
  },
  {
    path: '/facilities',
    component: FacilitiesPage,
    name: 'facilities',
  },
  {
    path: '/facilities/:id',
    component: FacilityPage,
    props: true,
    children: [
      {
        path: '',
        component: FacilityInfo,
        name: 'facility',
      },
      {
        path: 'chats',
        component: FacilityChats,
        name: 'facility-chats',
      },
      {
        path: 'repair-requests',
        component: FacilityRepairRequests,
        name: 'facility-repair-requests',
        props: true,
      },
      {
        path: 'docs',
        component: FacilityDocuments,
        name: 'facility-docs',
      },
      {
        path: 'transactions',
        component: FacilityTransactions,
        name: 'facility-transactions',
      },
    ],
  },
  {
    path: '/new-facility',
    component: NewFacilityPage,
    name: 'new-facility',
  },
]

const router = createRouter({
  history: createWebHistory(),
  routes,
})

router.beforeEach((to, from) => {
  const userStore = useUserStore()
  const { isAuth } = storeToRefs(userStore)

  if (!isAuth.value && to.name !== 'login' && to.name !== 'register') {
    return { name: 'login' }
  }
})
export default router
