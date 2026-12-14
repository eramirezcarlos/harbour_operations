<script setup lang="ts">
import { useMaintenanceStore } from './stores/maintenance'
const store = useMaintenanceStore()
</script>

<template>
  <header class="topbar">
    <span class="brand">⚓ Harbour Ops</span>
    <nav>
      <RouterLink to="/">Dashboard</RouterLink>
      <RouterLink to="/vessels">Vessels</RouterLink>
      <RouterLink to="/tasks">Maintenance</RouterLink>
    </nav>
  </header>
  <main class="container">
    <p v-if="store.error" class="alert" role="alert">{{ store.error }}</p>
    <RouterView />
  </main>
</template>
