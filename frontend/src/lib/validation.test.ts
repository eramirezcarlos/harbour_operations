import { describe, expect, it } from 'vitest'
import { isValidImo, validateTask } from './validation'

const base = { vesselId: 1, title: 'Inspect winch', notes: null, priority: 'Normal' as const, dueDate: '2026-12-20', recurrenceDays: null }
const today = new Date('2026-12-12')

describe('validateTask', () => {
  it('accepts a valid task', () => {
    expect(validateTask(base, today)).toEqual([])
  })
  it('requires a title and vessel', () => {
    expect(validateTask({ ...base, title: '  ', vesselId: 0 }, today)).toHaveLength(2)
  })
  it('rejects zero or fractional repeat intervals', () => {
    expect(validateTask({ ...base, recurrenceDays: 0 }, today)).toHaveLength(1)
    expect(validateTask({ ...base, recurrenceDays: 1.5 }, today)).toHaveLength(1)
  })
  it('rejects due dates more than a year back', () => {
    expect(validateTask({ ...base, dueDate: '2025-01-01' }, today)).toHaveLength(1)
  })
})

describe('isValidImo', () => {
  it('checks the IMO check digit', () => {
    expect(isValidImo('9074729')).toBe(true)
    expect(isValidImo('9074728')).toBe(false)
    expect(isValidImo('12345')).toBe(false)
  })
})
