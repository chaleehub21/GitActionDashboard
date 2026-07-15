/// Converts a run's duration_sec into a friendly "Xm Ys" string.
export function formatDuration(seconds: number | null | undefined): string {
  if (seconds == null) return '—'

  const mins = Math.floor(seconds / 60)
  const secs = seconds % 60

  if (mins === 0) return `${secs}s`
  if (secs === 0) return `${mins}m`
  return `${mins}m ${secs}s`
}

/// Formats an ISO timestamp for display; returns '—' when absent.
export function formatDateTime(iso: string | null | undefined): string {
  if (!iso) return '—'
  return new Date(iso).toLocaleString(undefined, {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
  })
}
