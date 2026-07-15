import type { WorkflowRunSummary } from '../types/api'

export type StatusColor = 'green' | 'red' | 'yellow' | 'gray'

/// Maps a run to the color-coded status the overview board shows (SPEC section 7.1).
export function statusColor(run: WorkflowRunSummary | null | undefined): StatusColor {
  if (!run) return 'gray'
  if (run.status !== 'completed') return 'yellow'

  switch (run.conclusion) {
    case 'success':
      return 'green'
    case 'failure':
    case 'timed_out':
      return 'red'
    default:
      return 'gray'
  }
}

const DOT_CLASS: Record<StatusColor, string> = {
  green: 'bg-green-500',
  red: 'bg-red-500',
  yellow: 'bg-yellow-400',
  gray: 'bg-gray-400',
}

export function statusDotClass(run: WorkflowRunSummary | null | undefined): string {
  return DOT_CLASS[statusColor(run)]
}
