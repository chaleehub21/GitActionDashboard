<script setup lang="ts">
import type { RepoOverview } from '../types/api'
import { statusDotClass } from './statusColor'
import { formatDateTime, formatDuration } from './format'

defineProps<{ repo: RepoOverview }>()
</script>

<template>
  <div
    class="rounded-lg border border-gray-200 dark:border-gray-700 p-4 flex flex-col gap-2 bg-white dark:bg-gray-800"
    data-testid="repo-card"
  >
    <div class="flex items-center justify-between gap-2">
      <span class="font-medium text-gray-900 dark:text-gray-100 truncate">{{ repo.repo }}</span>
      <span
        class="w-3 h-3 rounded-full shrink-0"
        data-testid="status-dot"
        :class="statusDotClass(repo.latestRun)"
        :title="repo.latestRun?.conclusion ?? repo.latestRun?.status ?? 'no runs'"
      />
    </div>

    <template v-if="repo.latestRun">
      <p class="text-sm text-gray-600 dark:text-gray-400 truncate">
        {{ repo.latestRun.workflowName }} #{{ repo.latestRun.runNumber }}
      </p>
      <p class="text-sm text-gray-500 dark:text-gray-500 truncate">
        {{ repo.latestRun.branch ?? '—' }} · {{ repo.latestRun.actor ?? '—' }}
      </p>
      <p class="text-xs text-gray-400 dark:text-gray-500">
        Started: {{ formatDateTime(repo.latestRun.startedAt) }}
      </p>
      <p class="text-xs text-gray-400 dark:text-gray-500">
        Finished: {{ formatDateTime(repo.latestRun.completedAt) }}
      </p>
      <p class="text-xs text-gray-400 dark:text-gray-500">
        {{ repo.latestRun.durationSec != null ? formatDuration(repo.latestRun.durationSec) : repo.latestRun.status }}
      </p>
    </template>
    <p v-else class="text-sm text-gray-400 dark:text-gray-500">No runs yet</p>
  </div>
</template>
