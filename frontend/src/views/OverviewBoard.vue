<script setup lang="ts">
import { onMounted, onUnmounted, ref, watch } from 'vue'
import type { HubConnection } from '@microsoft/signalr'
import type { RepoOverview, WorkflowRunSummary } from '../types/api'
import { getRepos } from '../api/repos'
import { createStatusConnection } from '../api/statusHub'
import RepoCard from '../components/RepoCard.vue'
import ManageRepos from './ManageRepos.vue'

const repos = ref<RepoOverview[]>([])
const connectionState = ref<'connecting' | 'live' | 'polling'>('connecting')
const view = ref<'board' | 'manage'>('board')

let connection: HubConnection | undefined
let pollTimer: ReturnType<typeof setInterval> | undefined

async function refresh() {
  repos.value = await getRepos()
}

function applyRunUpdate(run: WorkflowRunSummary) {
  const repo = repos.value.find((r) => r.repo === run.repo)
  if (repo) repo.latestRun = run
}

function startPolling() {
  if (pollTimer) return
  connectionState.value = 'polling'
  pollTimer = setInterval(refresh, 30_000)
}

onMounted(async () => {
  await refresh()

  connection = createStatusConnection(applyRunUpdate)
  connection.onclose(startPolling)

  try {
    await connection.start()
    connectionState.value = 'live'
  } catch {
    startPolling()
  }
})

onUnmounted(() => {
  if (pollTimer) clearInterval(pollTimer)
  connection?.stop()
})

// Tracked repos may have changed while on the "manage" tab, so refresh on return.
watch(view, (next) => {
  if (next === 'board') refresh()
})
</script>

<template>
  <div class="min-h-screen bg-gray-50 dark:bg-gray-900 p-6">
    <header class="flex items-center justify-between mb-6">
      <h1 class="text-2xl font-semibold text-gray-900 dark:text-gray-100">CI/CD Dashboard</h1>
      <div class="flex items-center gap-3">
        <span
          v-if="view === 'board'"
          class="text-xs px-2 py-1 rounded-full"
          :class="
            connectionState === 'live'
              ? 'bg-green-100 text-green-800 dark:bg-green-900 dark:text-green-200'
              : 'bg-yellow-100 text-yellow-800 dark:bg-yellow-900 dark:text-yellow-200'
          "
        >
          {{ connectionState === 'live' ? 'Live' : connectionState === 'polling' ? 'Polling (30s)' : 'Connecting…' }}
        </span>
        <button
          type="button"
          data-testid="view-toggle"
          class="text-sm px-3 py-1.5 rounded-md border border-gray-300 dark:border-gray-600 text-gray-700 dark:text-gray-200 hover:bg-gray-100 dark:hover:bg-gray-800"
          @click="view = view === 'board' ? 'manage' : 'board'"
        >
          {{ view === 'board' ? 'Manage repos' : 'Back to board' }}
        </button>
      </div>
    </header>

    <ManageRepos v-if="view === 'manage'" />
    <template v-else>
      <p v-if="repos.length === 0" class="text-gray-500 dark:text-gray-400">No repos tracked yet.</p>
      <div v-else class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
        <RepoCard v-for="repo in repos" :key="repo.repo" :repo="repo" />
      </div>
    </template>
  </div>
</template>
