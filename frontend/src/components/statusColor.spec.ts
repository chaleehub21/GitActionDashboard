import { describe, expect, it } from 'vitest'
import { statusColor } from './statusColor'
import type { WorkflowRunSummary } from '../types/api'

function run(overrides: Partial<WorkflowRunSummary>): WorkflowRunSummary {
  return {
    id: 1,
    repo: 'org/repo',
    workflowName: 'CI',
    runNumber: 1,
    runAttempt: 1,
    branch: 'main',
    actor: 'octocat',
    status: 'completed',
    conclusion: null,
    startedAt: null,
    completedAt: null,
    durationSec: null,
    ...overrides,
  }
}

describe('statusColor', () => {
  it('returns gray when there is no run', () => {
    expect(statusColor(null)).toBe('gray')
    expect(statusColor(undefined)).toBe('gray')
  })

  it('returns yellow while the run is still in progress or queued', () => {
    expect(statusColor(run({ status: 'in_progress', conclusion: null }))).toBe('yellow')
    expect(statusColor(run({ status: 'queued', conclusion: null }))).toBe('yellow')
  })

  it('returns green for a successful completed run', () => {
    expect(statusColor(run({ status: 'completed', conclusion: 'success' }))).toBe('green')
  })

  it.each(['failure', 'timed_out'])('returns red for a %s completed run', (conclusion) => {
    expect(statusColor(run({ status: 'completed', conclusion }))).toBe('red')
  })

  it('returns gray for a cancelled completed run', () => {
    expect(statusColor(run({ status: 'completed', conclusion: 'cancelled' }))).toBe('gray')
  })
})
