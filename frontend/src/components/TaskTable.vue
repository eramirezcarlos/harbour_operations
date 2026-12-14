<script setup lang="ts">
import type { MaintenanceTask } from '../types'
import StatusBadge from './StatusBadge.vue'

defineProps<{ tasks: MaintenanceTask[]; showActions?: boolean }>()
const emit = defineEmits<{ complete: [task: MaintenanceTask] }>()
</script>

<template>
  <table class="table">
    <thead>
      <tr>
        <th>Due</th><th>Vessel</th><th>Task</th><th>Priority</th><th>Status</th><th>Repeats</th>
        <th v-if="showActions"></th>
      </tr>
    </thead>
    <tbody>
      <tr v-for="t in tasks" :key="t.id" :class="{ muted: t.status === 'Completed' }">
        <td>{{ t.dueDate }}</td>
        <td>{{ t.vesselName }}</td>
        <td>
          {{ t.title }}
          <small v-if="t.completedBy" class="sub">by {{ t.completedBy }}</small>
        </td>
        <td><span :class="`prio prio--${t.priority.toLowerCase()}`">{{ t.priority }}</span></td>
        <td><StatusBadge :status="t.status" /></td>
        <td>{{ t.recurrenceDays ? `every ${t.recurrenceDays} d` : 'once' }}</td>
        <td v-if="showActions">
          <button v-if="t.status !== 'Completed'" class="btn btn--small" @click="emit('complete', t)">Complete</button>
        </td>
      </tr>
      <tr v-if="!tasks.length"><td colspan="7" class="empty">Nothing here.</td></tr>
    </tbody>
  </table>
</template>
