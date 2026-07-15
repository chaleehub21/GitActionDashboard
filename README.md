# actions-dashboard

A web dashboard for monitoring GitHub Actions workflow runs across the `Decomplica-Tech` org in
near real time: live status via webhooks + a polling fallback, an overview board, run history,
metrics, and Slack deploy notifications.

Full spec: [`../plan.md`](../plan.md).

## Status

| Phase | Deliverable | Status |
|---|---|---|
| 1 | Spec approved | Done |
| 2 | Backend ingest (webhook + polling) + DB schema | Done |
| 3 | Frontend overview board + SignalR live updates | Done |
| 4 | Metrics views + Slack alerting | Partial — Slack deploy start/finish notifications done; metrics UI not built yet |
| 5 | Staging deploy + smoke test → production sign-off | Not started |

Not yet implemented: GitHub OAuth login (section 10), run detail job/step breakdown (the data
model only stores run-level rows, not individual jobs/steps), 90-day retention cleanup job.

## Architecture

```
GitHub API/webhooks ──▶ Dashboard.Application (.NET 8, FastEndpoints)
                          ├─ Webhook receiver (HMAC-validated)
                          ├─ Polling worker (fallback reconciliation)
                          ├─ SignalR hub (/hub/status)
                          └─ Slack notifier (deploy start/finish)
                                │
                    ┌───────────┼───────────┐
                    ▼           ▼           ▼
                PostgreSQL    Redis     frontend (Vue 3 + Tailwind)
               (run history) (SignalR   served by its own nginx, which
                              backplane) also proxies /api and /hub to api
```

No separate reverse-proxy container: the `frontend` container's own nginx serves the built SPA
*and* proxies `/api`/`/hub` to `api` — one entrypoint, no CORS needed.

## Project structure

Layered per the team's standard .NET API template (Domain ← Infrastructure ← Application.Shared ←
Application; dependency direction is strictly one-way). This app has a single executable (no
separate admin/backoffice surface), so `Application` has no per-app suffix.

```
actions-dashboard/
├── docker-compose.yml
├── .env.example                     # copy to .env and fill in (never commit .env)
├── api/                              # .NET 8 + FastEndpoints
│   ├── Directory.Packages.props      # central NuGet package version management
│   ├── .editorconfig
│   ├── src/
│   │   ├── Dashboard.Domain/               # entities (WorkflowRun, TrackedRepo) — no framework deps
│   │   ├── Dashboard.Infrastructure/       # EF Core DbContext (DB-first), EntityConfiguration/, Migrations/*.sql
│   │   ├── Dashboard.Application.Shared/   # EndpointBase, GitHub/Slack services, webhook + polling ingestion
│   │   └── Dashboard.Application/          # Features/ (one file per use case), SignalR hub, Program.cs
│   └── tests/
│       ├── Dashboard.UnitTests/        # HMAC validation, payload mapping, notification logic
│       └── Dashboard.IntegrationTests/ # real Postgres via Testcontainers
└── frontend/                # Vue 3 + TypeScript + Tailwind v4 + Vite
    └── src/
        ├── api/              # REST client + SignalR client
        ├── components/       # RepoCard, status color mapping, date/duration formatting (+ *.spec.ts)
        └── views/            # OverviewBoard, ManageRepos (+ *.spec.ts)
```

## Prerequisites

- Docker + Docker Compose
- A GitHub App installed on the org with `actions:read` + `metadata:read`, subscribed to
  `workflow_run` and `workflow_job` events (see `plan.md` section 12.1)
- A Slack incoming webhook, if you want deploy notifications (section 12.3)

## Setup

1. Copy `.env.example` to `.env` and fill in every value:

   | Variable | Where it comes from |
   |---|---|
   | `GITHUB_APP_ID`, `GITHUB_APP_PRIVATE_KEY` (base64-encoded PEM), `GITHUB_APP_INSTALLATION_ID`, `GITHUB_WEBHOOK_SECRET` | GitHub App settings |
   | `GITHUB_OAUTH_CLIENT_ID`, `GITHUB_OAUTH_CLIENT_SECRET` | GitHub OAuth App (not yet wired up in code) |
   | `GITHUB_ORG` | your org name |
   | `SLACK_WEBHOOK_URL` | Slack incoming webhook URL |
   | `FRONTEND_ORIGIN` | frontend dev server origin, used for CORS |
   | `POLLING_INTERVAL_SECONDS` | fallback poll interval in seconds (default `60`) |
   | `ConnectionStrings__Postgres`, `ConnectionStrings__Redis` | defaults work as-is with `docker-compose.yml` |

2. In the GitHub App settings, set the **Webhook URL** to `https://<your-domain>/api/webhooks/github`
   (a tunnel like ngrok works for local dev — point it at whichever port the `api` container is
   published on, e.g. `ngrok http 8081`).

## Running

```bash
docker compose up -d --build
```

- Dashboard: `http://localhost:8082`
- API directly: `http://localhost:8081` (`/healthz` liveness, `/readyz` checks Postgres+Redis)
- Postgres: `docker compose exec postgres psql -U dashboard -d dashboard`

## Testing

Backend (from `api/`):
```bash
dotnet test                              # unit + integration (spins up real Postgres via Testcontainers)
dotnet test tests/Dashboard.UnitTests    # unit only, no Docker needed
```

Frontend (from `frontend/`):
```bash
npm test          # Vitest
npm run build     # typecheck + production build
```

## API reference

| Method | Path | Description |
|---|---|---|
| GET | `/api/runs` | List runs (filter: repo, status, branch, date range; paginated) |
| GET | `/api/runs/{id}` | Run detail (no job/step breakdown — not in the data model) |
| GET | `/api/repos` | Enabled tracked repos + latest run status |
| GET | `/api/repos/available` | All repos the GitHub App installation can see |
| PUT | `/api/repos/{owner}/{name}/tracking` | Enable/disable tracking for a repo |
| GET | `/api/metrics/summary` | Success rate, avg duration, failure count (`?days=7\|30`) |
| POST | `/api/webhooks/github` | GitHub webhook receiver (HMAC-validated) |
| WS | `/hub/status` | SignalR — live run status broadcast (`RunUpdated` event) |
| GET | `/healthz` | Liveness |
| GET | `/readyz` | Readiness (Postgres + Redis) |

## Notes

- Idempotency: runs are upserted keyed on `(id, run_attempt)`, safe against webhook redelivery
  and repeated polling of the same run.
- Slack notifications fire once per status transition (first sighting of `in_progress`, first
  sighting of `completed`), not on every webhook/poll — this is enforced by the upsert atomically
  returning the run's previous status, not a separate read.
