import * as signalR from '@microsoft/signalr'
import type { WorkflowRunSummary } from '../types/api'

/// SignalR client for WS /hub/status (SPEC section 3, 6, 7 — live run status broadcast).
export function createStatusConnection(onRunUpdated: (run: WorkflowRunSummary) => void): signalR.HubConnection {
  const connection = new signalR.HubConnectionBuilder()
    .withUrl('/hub/status')
    .withAutomaticReconnect()
    .build()

  connection.on('RunUpdated', onRunUpdated)
  return connection
}
