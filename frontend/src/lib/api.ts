import type {
  CreateTaskRequest, CreateVesselRequest, Dashboard, MaintenanceTask, TaskStatus, Vessel
} from '../types'

const BASE = import.meta.env.VITE_API_URL ?? '/api'

export class ApiError extends Error {
  constructor(message: string, public status: number) {
    super(message)
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await fetch(`${BASE}${path}`, {
    headers: { 'Content-Type': 'application/json' },
    // Send the login cookie. It is HttpOnly, so this code can never read it, only send it.
    credentials: 'same-origin',
    ...init
  })
  if (!res.ok) {
    // The API returns RFC 7807 problem details; surface the detail to the user.
    let message =
      res.status === 401 ? 'Please log in to make changes.'
      : res.status === 429 ? 'Too many attempts. Wait a minute and try again.'
      : `Request failed (${res.status})`
    try {
      const problem = await res.json()
      message = problem.detail ?? problem.title ?? message
      if (problem.errors) message = Object.values(problem.errors).flat().join(' ')
    } catch { /* not JSON */ }
    throw new ApiError(message, res.status)
  }
  if (res.status === 204) return undefined as T
  return res.json() as Promise<T>
}

export const api = {
  me: () => request<{ username: string | null }>('/auth/me'),
  login: (username: string, password: string) =>
    request<{ username: string }>('/auth/login', { method: 'POST', body: JSON.stringify({ username, password }) }),
  logout: () => request<void>('/auth/logout', { method: 'POST' }),
  dashboard: () => request<Dashboard>('/dashboard'),
  vessels: () => request<Vessel[]>('/vessels'),
  createVessel: (body: CreateVesselRequest) =>
    request<Vessel>('/vessels', { method: 'POST', body: JSON.stringify(body) }),
  tasks: (params: { vesselId?: number; status?: TaskStatus } = {}) => {
    const q = new URLSearchParams()
    if (params.vesselId) q.set('vesselId', String(params.vesselId))
    if (params.status) q.set('status', params.status)
    const qs = q.toString()
    return request<MaintenanceTask[]>(`/tasks${qs ? `?${qs}` : ''}`)
  },
  createTask: (body: CreateTaskRequest) =>
    request<MaintenanceTask>('/tasks', { method: 'POST', body: JSON.stringify(body) }),
  completeTask: (id: number, completedBy: string) =>
    request<{ completed: MaintenanceTask; nextOccurrence: MaintenanceTask | null }>(
      `/tasks/${id}/complete`, { method: 'POST', body: JSON.stringify({ completedBy }) })
}
