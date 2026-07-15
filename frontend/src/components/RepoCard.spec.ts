import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import RepoCard from './RepoCard.vue'
import type { RepoOverview } from '../types/api'

function repoWithRun(overrides: Partial<RepoOverview['latestRun']>): RepoOverview {
  return {
    repo: 'Decomplica-Tech/actions-dashboard',
    enabled: true,
    latestRun: {
      id: 1,
      repo: 'Decomplica-Tech/actions-dashboard',
      workflowName: 'CI',
      runNumber: 7,
      runAttempt: 1,
      branch: 'main',
      actor: 'octocat',
      status: 'completed',
      conclusion: 'success',
      startedAt: '2026-07-14T10:00:00Z',
      completedAt: '2026-07-14T10:05:00Z',
      durationSec: 300,
      ...overrides,
    },
  }
}

describe('RepoCard', () => {
  it('renders repo name, branch, actor and duration in minutes', () => {
    const wrapper = mount(RepoCard, { props: { repo: repoWithRun({}) } })

    expect(wrapper.text()).toContain('Decomplica-Tech/actions-dashboard')
    expect(wrapper.text()).toContain('CI #7')
    expect(wrapper.text()).toContain('main')
    expect(wrapper.text()).toContain('octocat')
    expect(wrapper.text()).toContain('5m')
  })

  it('renders the started and finished timestamps', () => {
    const wrapper = mount(RepoCard, { props: { repo: repoWithRun({}) } })

    expect(wrapper.text()).toContain('Started:')
    expect(wrapper.text()).toContain('Finished:')
  })

  it('shows a green dot for a successful run', () => {
    const wrapper = mount(RepoCard, { props: { repo: repoWithRun({ conclusion: 'success' }) } })
    expect(wrapper.get('[data-testid="status-dot"]').classes()).toContain('bg-green-500')
  })

  it('shows a red dot for a failed run', () => {
    const wrapper = mount(RepoCard, { props: { repo: repoWithRun({ conclusion: 'failure' }) } })
    expect(wrapper.get('[data-testid="status-dot"]').classes()).toContain('bg-red-500')
  })

  it('shows a yellow dot for a run still in progress', () => {
    const wrapper = mount(RepoCard, {
      props: { repo: repoWithRun({ status: 'in_progress', conclusion: null }) },
    })
    expect(wrapper.get('[data-testid="status-dot"]').classes()).toContain('bg-yellow-400')
  })

  it('shows a gray dot and "No runs yet" when the repo has no run history', () => {
    const wrapper = mount(RepoCard, {
      props: { repo: { repo: 'org/empty-repo', enabled: true, latestRun: null } },
    })

    expect(wrapper.get('[data-testid="status-dot"]').classes()).toContain('bg-gray-400')
    expect(wrapper.text()).toContain('No runs yet')
  })
})
