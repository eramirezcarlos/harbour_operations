export type VesselType = 'Tug' | 'Barge' | 'OffshoreSupply' | 'Ferry' | 'Workboat'
export type TaskPriority = 'Low' | 'Normal' | 'High' | 'Critical'
export type TaskStatus = 'Upcoming' | 'DueSoon' | 'Overdue' | 'Completed'

export interface Vessel {
  id: number
  name: string
  imoNumber: string
  type: VesselType
  homePort: string
  openTasks: number
  overdueTasks: number
}

export interface MaintenanceTask {
  id: number
  vesselId: number
  vesselName: string
  title: string
  notes: string | null
  priority: TaskPriority
  dueDate: string // yyyy-MM-dd
  recurrenceDays: number | null
  status: TaskStatus
  completedAtUtc: string | null
  completedBy: string | null
}

export interface Dashboard {
  vessels: number
  openTasks: number
  overdue: number
  dueSoon: number
  attention: MaintenanceTask[]
}

export interface CreateTaskRequest {
  vesselId: number
  title: string
  notes: string | null
  priority: TaskPriority
  dueDate: string
  recurrenceDays: number | null
}

export interface CreateVesselRequest {
  name: string
  imoNumber: string
  type: VesselType
  homePort: string
}
