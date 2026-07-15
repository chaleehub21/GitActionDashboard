export interface WorkflowRunSummary {
  id: number
  repo: string
  workflowName: string
  runNumber: number
  runAttempt: number
  branch: string | null
  actor: string | null
  status: string
  conclusion: string | null
  startedAt: string | null
  completedAt: string | null
  durationSec: number | null
}

export interface RepoOverview {
  repo: string
  enabled: boolean
  latestRun: WorkflowRunSummary | null
}

export interface AvailableRepo {
  repo: string
  isTracked: boolean
}
