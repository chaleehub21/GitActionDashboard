<script setup lang="ts">
import { onMounted, ref } from 'vue'
import type { AvailableRepo } from '../types/api'
import { getAvailableRepos, setRepoTracking } from '../api/repos'

const repos = ref<AvailableRepo[]>([])
const loading = ref(true)
const error = ref<string | null>(null)
const pending = ref<Set<string>>(new Set())

async function load() {
  loading.value = true
  error.value = null
  try {
    repos.value = await getAvailableRepos()
  } catch {
    error.value = 'Failed to load repositories from GitHub.'
  } finally {
    loading.value = false
  }
}

async function toggle(repo: AvailableRepo) {
  const [owner, name] = repo.repo.split('/')
  const next = !repo.isTracked
  pending.value.add(repo.repo)
  try {
    await setRepoTracking(owner, name, next)
    repo.isTracked = next
  } catch {
    error.value = `Failed to update tracking for ${repo.repo}.`
  } finally {
    pending.value.delete(repo.repo)
  }
}

onMounted(load)
</script>

<template>
  <div>
    <div class="flex items-center justify-between mb-4">
      <h2 class="text-lg font-medium text-gray-900 dark:text-gray-100">Manage tracked repositories</h2>
      <button
        type="button"
        class="text-sm text-gray-500 hover:text-gray-700 dark:text-gray-400 dark:hover:text-gray-200"
        @click="load"
      >
        Refresh
      </button>
    </div>

    <p v-if="error" class="text-sm text-red-600 dark:text-red-400 mb-4" data-testid="error-message">
      {{ error }}
    </p>
    <p v-if="loading" class="text-gray-500 dark:text-gray-400">Loading repositories…</p>

    <ul
      v-else
      class="divide-y divide-gray-200 dark:divide-gray-700 rounded-lg border border-gray-200 dark:border-gray-700"
    >
      <li v-for="repo in repos" :key="repo.repo" class="flex items-center justify-between px-4 py-3">
        <span class="text-sm text-gray-900 dark:text-gray-100">{{ repo.repo }}</span>
        <button
          type="button"
          role="switch"
          :aria-checked="repo.isTracked"
          :disabled="pending.has(repo.repo)"
          data-testid="tracking-toggle"
          class="relative inline-flex h-6 w-11 shrink-0 items-center rounded-full transition-colors disabled:opacity-50"
          :class="repo.isTracked ? 'bg-green-500' : 'bg-gray-300 dark:bg-gray-600'"
          @click="toggle(repo)"
        >
          <span
            class="inline-block h-4 w-4 transform rounded-full bg-white transition-transform"
            :class="repo.isTracked ? 'translate-x-6' : 'translate-x-1'"
          />
        </button>
      </li>
    </ul>

    <p v-if="!loading && repos.length === 0" class="text-gray-500 dark:text-gray-400 mt-4">
      No repositories visible to the GitHub App installation.
    </p>
  </div>
</template>
