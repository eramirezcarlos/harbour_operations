<script setup lang="ts">
import { onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useMaintenanceStore } from './stores/maintenance'
import { useAuthStore } from './stores/auth'

const store = useMaintenanceStore()
const auth = useAuthStore()
const router = useRouter()
onMounted(auth.load)

async function logout() {
  await auth.logout()
  router.push('/')
}
</script>

<template>
  <header class="topbar">
    <span class="brand">⚓ Harbour Ops</span>
    <nav>
      <RouterLink to="/">Dashboard</RouterLink>
      <RouterLink to="/vessels">Vessels</RouterLink>
      <RouterLink to="/tasks">Maintenance</RouterLink>
      <button v-if="auth.isAdmin" class="btn btn--small" @click="logout">Log out {{ auth.username }}</button>
      <RouterLink v-else to="/login">Log in</RouterLink>
    </nav>
  </header>
  <main class="container">
    <p v-if="store.error" class="alert" role="alert">{{ store.error }}</p>
    <RouterView />
  </main>
</template>
