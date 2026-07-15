import { apiGet, apiPut } from './client'
import type { AvailableRepo, RepoOverview } from '../types/api'

export function getRepos(): Promise<RepoOverview[]> {
  return apiGet<RepoOverview[]>('/api/repos')
}

export function getAvailableRepos(): Promise<AvailableRepo[]> {
  return apiGet<AvailableRepo[]>('/api/repos/available')
}

export function setRepoTracking(owner: string, name: string, enabled: boolean): Promise<void> {
  return apiPut(`/api/repos/${owner}/${name}/tracking`, { enabled })
}
