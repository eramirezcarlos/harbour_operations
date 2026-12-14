<script setup lang="ts">
import { onMounted } from 'vue'
import { useMaintenanceStore } from '../stores/maintenance'
import TaskTable from '../components/TaskTable.vue'

const store = useMaintenanceStore()
onMounted(store.loadDashboard)
</script>

<template>
  <h1>Fleet maintenance</h1>
  <section v-if="store.dashboard" class="tiles">
    <div class="tile"><span class="tile__value">{{ store.dashboard.vessels }}</span>Vessels</div>
    <div class="tile"><span class="tile__value">{{ store.dashboard.openTasks }}</span>Open tasks</div>
    <div class="tile tile--warn"><span class="tile__value">{{ store.dashboard.dueSoon }}</span>Due in 7 days</div>
    <div class="tile tile--danger"><span class="tile__value">{{ store.dashboard.overdue }}</span>Overdue</div>
  </section>
  <h2>Needs attention</h2>
  <TaskTable v-if="store.dashboard" :tasks="store.dashboard.attention" />
</template>
