<script setup lang="ts">
import type { TaskStatus } from '../types'
defineProps<{ status: TaskStatus }>()
const labels: Record<TaskStatus, string> = { Upcoming: 'Upcoming', DueSoon: 'Due soon', Overdue: 'Overdue', Completed: 'Done' }
</script>

<template>
  <span class="badge" :class="`badge--${status.toLowerCase()}`">{{ labels[status] }}</span>
</template>
