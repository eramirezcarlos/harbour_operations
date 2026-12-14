import { createRouter, createWebHistory } from 'vue-router'
import DashboardView from './views/DashboardView.vue'

export const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', component: DashboardView },
    { path: '/vessels', component: () => import('./views/VesselsView.vue') },
    { path: '/tasks', component: () => import('./views/TasksView.vue') },
    { path: '/login', component: () => import('./views/LoginView.vue') }
  ]
})
