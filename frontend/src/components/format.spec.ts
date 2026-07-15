import { describe, expect, it } from 'vitest'
import { formatDateTime, formatDuration } from './format'

describe('formatDuration', () => {
  it('returns an em dash when duration is missing', () => {
    expect(formatDuration(null)).toBe('—')
    expect(formatDuration(undefined)).toBe('—')
  })

  it('shows only seconds when under a minute', () => {
    expect(formatDuration(38)).toBe('38s')
    expect(formatDuration(0)).toBe('0s')
  })

  it('shows only minutes when the duration is an exact number of minutes', () => {
    expect(formatDuration(300)).toBe('5m')
    expect(formatDuration(60)).toBe('1m')
  })

  it('shows minutes and seconds otherwise', () => {
    expect(formatDuration(173)).toBe('2m 53s')
    expect(formatDuration(90)).toBe('1m 30s')
  })
})

describe('formatDateTime', () => {
  it('returns an em dash when the timestamp is missing', () => {
    expect(formatDateTime(null)).toBe('—')
    expect(formatDateTime(undefined)).toBe('—')
  })

  it('formats a valid ISO timestamp into a readable date and time', () => {
    const result = formatDateTime('2026-07-14T10:13:12Z')

    expect(result).toContain('2026')
    expect(result).toMatch(/Jul/i)
  })

  it('uses 24-hour time, not 12-hour AM/PM', () => {
    const result = formatDateTime('2026-07-14T22:13:12Z')

    expect(result).not.toMatch(/\s(AM|PM)\b/i)
  })
})
