import type { CreateTaskRequest } from '../types'

/** Client-side checks that mirror the API rules, so crews get instant feedback. */
export function validateTask(t: CreateTaskRequest, today = new Date()): string[] {
  const errors: string[] = []
  if (!t.vesselId) errors.push('Choose a vessel.')
  if (!t.title.trim()) errors.push('Title is required.')
  if (t.title.length > 200) errors.push('Title must be 200 characters or fewer.')
  if (!/^\d{4}-\d{2}-\d{2}$/.test(t.dueDate)) {
    errors.push('Due date is required.')
  } else {
    const oneYearAgo = new Date(today)
    oneYearAgo.setFullYear(today.getFullYear() - 1)
    if (new Date(t.dueDate) < oneYearAgo) errors.push('Due date cannot be more than a year in the past.')
  }
  if (t.recurrenceDays !== null && (t.recurrenceDays < 1 || t.recurrenceDays > 3650 || !Number.isInteger(t.recurrenceDays))) {
    errors.push('Repeat interval must be a whole number of days between 1 and 3650.')
  }
  return errors
}

export function isValidImo(imo: string): boolean {
  if (!/^\d{7}$/.test(imo)) return false
  const sum = [...imo.slice(0, 6)].reduce((acc, d, i) => acc + Number(d) * (7 - i), 0)
  return sum % 10 === Number(imo[6])
}
