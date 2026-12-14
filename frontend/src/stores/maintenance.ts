import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { api } from '../lib/api'
import type { CreateTaskRequest, CreateVesselRequest, Dashboard, MaintenanceTask, TaskStatus, Vessel } from '../types'

export const useMaintenanceStore = defineStore('maintenance', () => {
  const vessels = ref<Vessel[]>([])
  const tasks = ref<MaintenanceTask[]>([])
  const dashboard = ref<Dashboard | null>(null)
  const loading = ref(false)
  const error = ref<string | null>(null)

  const vesselOptions = computed(() => vessels.value.map(v => ({ value: v.id, label: `${v.name} (IMO ${v.imoNumber})` })))

  async function run<T>(fn: () => Promise<T>): Promise<T | undefined> {
    loading.value = true
    error.value = null
    try {
      return await fn()
    } catch (e) {
      error.value = e instanceof Error ? e.message : String(e)
      return undefined
    } finally {
      loading.value = false
    }
  }

  const loadDashboard = () => run(async () => { dashboard.value = await api.dashboard() })
  const loadVessels = () => run(async () => { vessels.value = await api.vessels() })
  const loadTasks = (filter: { vesselId?: number; status?: TaskStatus } = {}) =>
    run(async () => { tasks.value = await api.tasks(filter) })

  const addVessel = (req: CreateVesselRequest) => run(async () => {
    await api.createVessel(req)
    await loadVessels()
    return true
  })

  const addTask = (req: CreateTaskRequest) => run(async () => {
    const created = await api.createTask(req)
    tasks.value = [...tasks.value, created].sort((a, b) => a.dueDate.localeCompare(b.dueDate))
    return created
  })

  const completeTask = (id: number, completedBy: string) => run(async () => {
    const { completed, nextOccurrence } = await api.completeTask(id, completedBy)
    tasks.value = tasks.value.map(t => (t.id === id ? completed : t))
    if (nextOccurrence) tasks.value.push(nextOccurrence)
    return nextOccurrence
  })

  return { vessels, tasks, dashboard, loading, error, vesselOptions, loadDashboard, loadVessels, loadTasks, addVessel, addTask, completeTask }
})
