import { afterEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import ManageRepos from './ManageRepos.vue'
import * as reposApi from '../api/repos'
import type { AvailableRepo } from '../types/api'

vi.mock('../api/repos')

afterEach(() => {
  vi.resetAllMocks()
})

function mockRepos(repos: AvailableRepo[]) {
  vi.mocked(reposApi.getAvailableRepos).mockResolvedValue(repos)
}

describe('ManageRepos', () => {
  it('lists available repos with their tracking state', async () => {
    mockRepos([
      { repo: 'org/tracked-repo', isTracked: true },
      { repo: 'org/untracked-repo', isTracked: false },
    ])

    const wrapper = mount(ManageRepos)
    await flushPromises()

    expect(wrapper.text()).toContain('org/tracked-repo')
    expect(wrapper.text()).toContain('org/untracked-repo')

    const toggles = wrapper.findAll('[data-testid="tracking-toggle"]')
    expect(toggles).toHaveLength(2)
    expect(toggles[0].attributes('aria-checked')).toBe('true')
    expect(toggles[1].attributes('aria-checked')).toBe('false')
  })

  it('enables tracking when toggling an untracked repo', async () => {
    mockRepos([{ repo: 'org/untracked-repo', isTracked: false }])
    vi.mocked(reposApi.setRepoTracking).mockResolvedValue(undefined)

    const wrapper = mount(ManageRepos)
    await flushPromises()

    await wrapper.get('[data-testid="tracking-toggle"]').trigger('click')
    await flushPromises()

    expect(reposApi.setRepoTracking).toHaveBeenCalledWith('org', 'untracked-repo', true)
    expect(wrapper.get('[data-testid="tracking-toggle"]').attributes('aria-checked')).toBe('true')
  })

  it('disables tracking when toggling a tracked repo', async () => {
    mockRepos([{ repo: 'org/tracked-repo', isTracked: true }])
    vi.mocked(reposApi.setRepoTracking).mockResolvedValue(undefined)

    const wrapper = mount(ManageRepos)
    await flushPromises()

    await wrapper.get('[data-testid="tracking-toggle"]').trigger('click')
    await flushPromises()

    expect(reposApi.setRepoTracking).toHaveBeenCalledWith('org', 'tracked-repo', false)
    expect(wrapper.get('[data-testid="tracking-toggle"]').attributes('aria-checked')).toBe('false')
  })

  it('shows an error and leaves state unchanged when the toggle request fails', async () => {
    mockRepos([{ repo: 'org/tracked-repo', isTracked: true }])
    vi.mocked(reposApi.setRepoTracking).mockRejectedValue(new Error('network error'))

    const wrapper = mount(ManageRepos)
    await flushPromises()

    await wrapper.get('[data-testid="tracking-toggle"]').trigger('click')
    await flushPromises()

    expect(wrapper.get('[data-testid="error-message"]').text()).toContain('org/tracked-repo')
    expect(wrapper.get('[data-testid="tracking-toggle"]').attributes('aria-checked')).toBe('true')
  })
})
