<script setup lang="ts">
import { computed, onMounted, reactive } from 'vue'
import { useMaintenanceStore } from '../stores/maintenance'
import { useAuthStore } from '../stores/auth'
import { isValidImo } from '../lib/validation'
import type { CreateVesselRequest, VesselType } from '../types'

const store = useMaintenanceStore()
const auth = useAuthStore()
onMounted(store.loadVessels)

const types: VesselType[] = ['Tug', 'Barge', 'OffshoreSupply', 'Ferry', 'Workboat']
const form = reactive<CreateVesselRequest>({ name: '', imoNumber: '', type: 'Tug', homePort: '' })
const imoError = computed(() => form.imoNumber && !isValidImo(form.imoNumber) ? 'Not a valid IMO number' : '')

async function submit() {
  if (!form.name.trim() || imoError.value) return
  if (await store.addVessel({ ...form })) Object.assign(form, { name: '', imoNumber: '', homePort: '' })
}
</script>

<template>
  <h1>Vessels</h1>
  <table class="table">
    <thead><tr><th>Name</th><th>IMO</th><th>Type</th><th>Home port</th><th>Open</th><th>Overdue</th></tr></thead>
    <tbody>
      <tr v-for="v in store.vessels" :key="v.id">
        <td><RouterLink :to="{ path: '/tasks', query: { vesselId: v.id } }">{{ v.name }}</RouterLink></td>
        <td>{{ v.imoNumber }}</td><td>{{ v.type }}</td><td>{{ v.homePort }}</td>
        <td>{{ v.openTasks }}</td>
        <td :class="{ danger: v.overdueTasks > 0 }">{{ v.overdueTasks }}</td>
      </tr>
    </tbody>
  </table>

  <p v-if="!auth.isAdmin" class="notice"><RouterLink to="/login">Log in</RouterLink> to add vessels.</p>
  <h2 v-if="auth.isAdmin">Add vessel</h2>
  <form v-if="auth.isAdmin" class="form" @submit.prevent="submit">
    <label>Name <input v-model="form.name" required maxlength="120" /></label>
    <label>IMO number
      <input v-model="form.imoNumber" required inputmode="numeric" maxlength="7" />
      <small v-if="imoError" class="field-error">{{ imoError }}</small>
    </label>
    <label>Type <select v-model="form.type"><option v-for="t in types" :key="t">{{ t }}</option></select></label>
    <label>Home port <input v-model="form.homePort" maxlength="120" /></label>
    <button class="btn" :disabled="store.loading">Add vessel</button>
  </form>
</template>
