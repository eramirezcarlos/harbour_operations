<script setup lang="ts">
import { onMounted, reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useMaintenanceStore } from '../stores/maintenance'
import { useAuthStore } from '../stores/auth'
import { validateTask } from '../lib/validation'
import TaskTable from '../components/TaskTable.vue'
import type { CreateTaskRequest, MaintenanceTask, TaskPriority, TaskStatus } from '../types'

const store = useMaintenanceStore()
const auth = useAuthStore()
const route = useRoute()
const router = useRouter()

const filter = reactive<{ vesselId?: number; status?: TaskStatus }>({
  vesselId: route.query.vesselId ? Number(route.query.vesselId) : undefined,
  status: (route.query.status as TaskStatus) || undefined
})

onMounted(async () => {
  await store.loadVessels()
  await store.loadTasks(filter)
})

watch(filter, f => {
  router.replace({ query: { ...(f.vesselId && { vesselId: f.vesselId }), ...(f.status && { status: f.status }) } })
  store.loadTasks(f)
})

const priorities: TaskPriority[] = ['Low', 'Normal', 'High', 'Critical']
const emptyForm = (): CreateTaskRequest => ({
  vesselId: filter.vesselId ?? 0, title: '', notes: null, priority: 'Normal',
  dueDate: new Date().toISOString().slice(0, 10), recurrenceDays: null
})
const form = reactive<CreateTaskRequest>(emptyForm())
const errors = ref<string[]>([])
const notice = ref('')

async function submit() {
  errors.value = validateTask(form)
  if (errors.value.length) return
  if (await store.addTask({ ...form })) Object.assign(form, emptyForm())
}

async function complete(task: MaintenanceTask) {
  const who = window.prompt(`Who completed "${task.title}"?`)
  if (!who?.trim()) return
  const next = await store.completeTask(task.id, who)
  notice.value = next ? `Done. Next "${next.title}" scheduled for ${next.dueDate}.` : 'Done.'
}
</script>

<template>
  <h1>Maintenance tasks</h1>
  <div class="filters">
    <label>Vessel
      <select v-model="filter.vesselId">
        <option :value="undefined">All vessels</option>
        <option v-for="o in store.vesselOptions" :key="o.value" :value="o.value">{{ o.label }}</option>
      </select>
    </label>
    <label>Status
      <select v-model="filter.status">
        <option :value="undefined">Any</option>
        <option value="Overdue">Overdue</option>
        <option value="DueSoon">Due soon</option>
        <option value="Upcoming">Upcoming</option>
        <option value="Completed">Completed</option>
      </select>
    </label>
  </div>
  <p v-if="notice" class="notice">{{ notice }}</p>
  <TaskTable :tasks="store.tasks" :show-actions="auth.isAdmin" @complete="complete" />

  <p v-if="!auth.isAdmin" class="notice"><RouterLink to="/login">Log in</RouterLink> to add or complete tasks.</p>
  <h2 v-if="auth.isAdmin">New task</h2>
  <form v-if="auth.isAdmin" class="form" novalidate @submit.prevent="submit">
    <ul v-if="errors.length" class="field-error">
      <li v-for="e in errors" :key="e">{{ e }}</li>
    </ul>
    <label>Vessel
      <select v-model.number="form.vesselId">
        <option :value="0" disabled>Choose…</option>
        <option v-for="o in store.vesselOptions" :key="o.value" :value="o.value">{{ o.label }}</option>
      </select>
    </label>
    <label>Title <input v-model="form.title" maxlength="200" /></label>
    <label>Priority <select v-model="form.priority"><option v-for="p in priorities" :key="p">{{ p }}</option></select></label>
    <label>Due date <input v-model="form.dueDate" type="date" /></label>
    <label>Repeat every (days)
      <input :value="form.recurrenceDays ?? ''" type="number" min="1" placeholder="One-off"
             @input="form.recurrenceDays = ($event.target as HTMLInputElement).value === '' ? null : Number(($event.target as HTMLInputElement).value)" />
    </label>
    <label class="wide">Notes <textarea v-model="form.notes" rows="2" /></label>
    <button class="btn" :disabled="store.loading">Add task</button>
  </form>
</template>
