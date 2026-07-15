# Architecture 001: Baseline System Architecture

| Field | Value |
|---|---|
| Status | Draft (pending user review) |
| Created | 2026-07-15 |
| Source | Reverse-documented from current codebase + `../plan.md` (original SPEC v0.7) |

## 1. Overview

`actions-dashboard` is a web dashboard for monitoring GitHub Actions workflow runs across the
`Decomplica-Tech` org in near real time: live status via webhooks + a polling fallback, an
overview board, run history, metrics, and Slack deploy notifications.

## 2. Tech Stack

### Backend — `api/` (.NET 8)
- **FastEndpoints 8.2** — REPR pattern (Request-Endpoint-Response), no MVC controllers
- **Entity Framework Core 8** (`Npgsql.EntityFrameworkCore.PostgreSQL`) — database-first: `DashboardDbContext` only maps entities to the schema, it has **no EF Core migrations of its own**. Schema is owned by hand-written `.sql` files in `Dashboard.Infrastructure/Migrations/`, applied at startup by a custom `MigrationRunner` (embeds each `.sql` as an assembly resource, runs them in filename order, idempotent via `IF NOT EXISTS` DDL — not `dotnet ef database update`)
- **SignalR** + `Microsoft.AspNetCore.SignalR.StackExchangeRedis` — live status push, Redis-backed backplane
- **StackExchange.Redis** — cache + SignalR backplane
- **Serilog** (`Serilog.AspNetCore`, `Serilog.Sinks.Console`, `Serilog.Sinks.PostgreSQL`) — structured logging to console + Postgres
- **AspNetCore.HealthChecks.NpgSql / .Redis** — `/healthz`, `/readyz`
- Tests: **xUnit**, **NSubstitute**, **FluentAssertions**, **Testcontainers.PostgreSql** (integration tests against a real Postgres)
- NuGet versions centrally managed via `Directory.Packages.props`

### Frontend — `frontend/`
- **Vue 3** (`^3.5`) + **TypeScript**
- **Vite** (build tool) + **vue-tsc** (typecheck on build)
- **Tailwind CSS v4** (`@tailwindcss/vite` plugin)
- **@microsoft/signalr** — SignalR client for live updates
- **Vitest** + **@vue/test-utils** + **jsdom** — component tests

### Infra
- **Docker Compose**: `postgres` (16-alpine), `redis` (7-alpine), `api`, `frontend`
- **No standalone reverse-proxy container** — the `frontend` container's own nginx serves the
  built SPA *and* proxies `/api` and `/hub` to the `api` container. One entrypoint, no CORS needed
  between frontend and backend in production.
- PostgreSQL 16 — run history storage
- Redis 7 — SignalR backplane (not currently used as a general cache)

## 3. System Diagram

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

## 4. Backend Layering

Layered per the team's standard .NET API template. Dependency direction is **strictly one-way**:

```
Dashboard.Domain  ←  Dashboard.Infrastructure  ←  Dashboard.Application.Shared  ←  Dashboard.Application
```

- **`Dashboard.Domain`** — entities (`WorkflowRun`, `TrackedRepo`), no framework dependencies
- **`Dashboard.Infrastructure`** — EF Core `DbContext` (DB-first), `EntityConfiguration/`, `Migrations/*.sql`
- **`Dashboard.Application.Shared`** — `EndpointBase`, GitHub/Slack services, webhook + polling ingestion logic
- **`Dashboard.Application`** — `Features/` (one folder per use case), SignalR hub, `Program.cs` (the entrypoint)

This app has a single executable (no separate admin/backoffice surface), so `Application` carries
no per-app suffix — unlike other team projects that may have `Application.Admin`, etc.

### Endpoint convention (FastEndpoints REPR)

New endpoints follow a 3-level base chain — only the bottom level is ever written by hand:

1. **`EndpointBase<TRequest,TResponse>` / `EndpointWithoutRequestBase<TResponse>`**
   (`api/src/Dashboard.Application.Shared/EndpointBase.cs`) — shared across all features. Seals
   `HandleAsync`, adds uniform logging (entry, non-2xx result, unhandled exception), and forces
   the concrete endpoint to only implement `HandleRequestAsync`.
2. **`{Resource}AbstractEndpoint<TRequest,TResponse>`** — one per Feature folder (e.g.
   `Features/Repos/Abstract/ReposAbstractEndpoint.cs`, same pattern for `Runs`, `Metrics`,
   `Webhooks`). Sets the FastEndpoints Swagger tag (e.g. `"📦 Repos"`) and currently calls
   `AllowAnonymous()` for every endpoint in that resource (see Auth below).
3. **Concrete endpoint** (e.g. `Features/Repos/SetRepoTracking.cs`) — declares the route
   (`this.Get(...)`/`Put(...)`/`Post(...)`) in `Configure()` and implements `HandleRequestAsync`
   only. Request/response are `record`s colocated in the same file.

When adding a new resource area, add its own `Abstract/{Resource}AbstractEndpoint.cs` first, then
concrete endpoints under `Features/{Resource}/`.

### Shared ingestion pipeline

Both entry points that bring in run data — the webhook receiver
(`Application.Shared/Webhooks/GithubWebhookProcessor.cs`) and the polling worker
(`Application.Shared/Polling/WorkflowRunPollingWorker.cs`) — funnel through the same three-step
pipeline instead of duplicating logic:

1. `WorkflowRunIngestion.UpsertAsync(db, run)` — idempotent upsert, returns the row's *previous*
   status (or `null` if new)
2. `IWorkflowRunBroadcaster.RunUpdatedAsync(run)` — pushes `RunUpdated` over SignalR
3. `DeployNotificationDispatcher.DispatchAsync(slackNotifier, previousStatus, run)` — fires a
   Slack message only on first transition into `in_progress` / `completed`

Any future ingestion source (e.g. a manual re-sync endpoint) should call into this same pipeline
rather than re-implementing upsert/broadcast/notify.

**Convention note**: Slack notification copy in `DeployNotificationDispatcher` is written in Thai
(e.g. `"กำลังทำการ :rocket: Deploy {repo} ครับ"`) — keep new user-facing Slack messages consistent
with that unless told otherwise.

## 5. Project / Folder Structure

```
actions-dashboard/
├── docker-compose.yml
├── .env.example                     # copy to .env and fill in (never commit .env)
├── document/                         # architecture / specs / tickets (this workflow)
│   ├── architecture/
│   ├── specs/
│   └── ticket/{1.todo,2.doing,3.done}/
├── api/                              # .NET 8 + FastEndpoints
│   ├── Directory.Packages.props      # central NuGet package version management
│   ├── src/
│   │   ├── Dashboard.Domain/               # entities — no framework deps
│   │   ├── Dashboard.Infrastructure/       # EF Core DbContext, EntityConfiguration/, Migrations/
│   │   ├── Dashboard.Application.Shared/   # Models/, Notifications/, Polling/, Services/{GithubService,SlackService}/, Webhooks/
│   │   └── Dashboard.Application/          # Features/{Metrics,Repos,Runs,Webhooks}/ (+ empty Health/ placeholder), Hubs/, Notifications/, Program.cs
│   └── tests/
│       ├── Dashboard.UnitTests/        # HMAC validation, payload mapping, notification logic
│       └── Dashboard.IntegrationTests/ # real Postgres via Testcontainers
└── frontend/                # Vue 3 + TypeScript + Tailwind v4 + Vite
    └── src/
        ├── api/
        │   ├── client.ts        # thin fetch wrapper: apiGet<T>/apiPut, base URL from VITE_API_BASE_URL
        │   ├── repos.ts         # repo-tracking REST calls
        │   └── statusHub.ts     # SignalR client — connects /hub/status, listens for `RunUpdated`
        ├── components/       # RepoCard.vue, statusColor.ts, format.ts (+ *.spec.ts colocated)
        ├── views/            # OverviewBoard.vue, ManageRepos.vue (+ *.spec.ts) — no Metrics view yet
        ├── types/api.ts      # WorkflowRunSummary, RepoOverview, AvailableRepo
        └── assets/
```

There is no `views/Metrics*.vue` yet — this is the concrete gap behind the "metrics UI not built"
line in the status table below; the backend endpoint (`GET /api/metrics/summary`) already exists.

## 6. Data Ingestion & Flow

1. **Webhooks (primary)** — GitHub App subscribed to `workflow_run`/`workflow_job` events →
   `POST /api/webhooks/github` → HMAC (`X-Hub-Signature-256`) validated → upserted.
2. **Polling (fallback)** — background worker polls per tracked repo every
   `POLLING_INTERVAL_SECONDS` (default 60s) to reconcile missed webhook events.
3. **Idempotency** — runs are upserted keyed on `(id, run_attempt)`, safe against webhook
   redelivery and repeated polling of the same run.
4. **Live update** — upsert broadcasts `RunUpdated` over the SignalR hub (`/hub/status`) to
   connected frontend clients.
5. **Slack notification** — fires once per status transition (first sighting of `in_progress`,
   first sighting of `completed`); enforced by the upsert atomically returning the run's previous
   status, not a separate read.

## 7. API Surface

FastEndpoints route prefix is `api` (set once in `Program.cs`, not per-endpoint). Errors use RFC
7807 ProblemDetails.

| Method | Path | Description |
|---|---|---|
| GET | `/api/runs` | List runs. Filters: `repo`, `status`, `branch`, `from`/`to` (date range); paginated via `page`/`pageSize` (default 20, max 200) |
| GET | `/api/runs/{id}` | Run detail (no job/step breakdown — not in the data model) |
| GET | `/api/repos` | Enabled tracked repos + latest run status |
| GET | `/api/repos/available` | All repos the GitHub App installation can see |
| PUT | `/api/repos/{owner}/{name}/tracking` | Enable/disable tracking for a repo |
| GET | `/api/metrics/summary` | Success rate, avg duration, failure count. `?repo=` optional, `?days=` 7 or 30 (default 7). **Backend implemented**; no frontend view consumes it yet (see status table) |
| POST | `/api/webhooks/github` | GitHub webhook receiver, HMAC-validated (`X-Hub-Signature-256`); handles `workflow_run`/`workflow_job` events |
| WS | `/hub/status` | SignalR — broadcast-only hub (`StatusHub`, no client-invokable methods), pushes `RunUpdated` |
| GET | `/healthz` | Liveness only — no dependency checks (`Predicate = _ => false`) |
| GET | `/readyz` | Readiness — runs all registered health checks (Postgres + Redis) |

`/healthz` and `/readyz` are mapped directly on `app` in `Program.cs` via ASP.NET Core's built-in
health checks middleware — **not** a FastEndpoints feature. `Features/Health/` exists as a folder
but is currently empty; don't assume it holds the health check code.

### Auth & CORS (current state)

- **No authentication is enforced anywhere yet.** `AddAuthentication()`/`AddAuthorization()` are
  registered in `Program.cs` with no scheme configured — just enough for DI to resolve. Every
  `{Resource}AbstractEndpoint` explicitly calls `AllowAnonymous()`. GitHub OAuth (original spec
  §10) is not wired up; there's no login flow and no concept of a "current user" (e.g.
  `TrackedRepo.AddedBy` is always `null` today, with a `TODO` marking where the authenticated
  user would go once OAuth exists).
- **CORS** is a dev-time concern only: a single default policy allows `FRONTEND_ORIGIN` (default
  `http://localhost:5173`) with any header/method + credentials. In the deployed topology (§2/§3),
  the frontend's own nginx proxies `/api` and `/hub` same-origin, so CORS doesn't come into play.

## 8. Configuration (Environment Variables)

Defined in `.env.example` at repo root:

| Variable | Purpose |
|---|---|
| `GITHUB_APP_ID`, `GITHUB_APP_PRIVATE_KEY`, `GITHUB_APP_INSTALLATION_ID`, `GITHUB_WEBHOOK_SECRET` | GitHub App auth + webhook HMAC |
| `GITHUB_OAUTH_CLIENT_ID`, `GITHUB_OAUTH_CLIENT_SECRET` | GitHub OAuth App (**not yet wired into code**) |
| `GITHUB_ORG` | Org name to scope repos to |
| `SLACK_WEBHOOK_URL`, `SLACK_WEBHOOK_URL_SUCCESS` | Slack incoming webhooks (failure / success channels) |
| `ConnectionStrings__Postgres`, `ConnectionStrings__Redis` | Infra connection strings |
| `FRONTEND_ORIGIN` | Frontend dev server origin, for CORS (dev only) |
| `POLLING_INTERVAL_SECONDS` | Fallback polling worker interval (default `60`) |

## 9. Ports (local `docker compose up`)

| Service | Port |
|---|---|
| `frontend` (dashboard UI) | `8082` → container `80` |
| `api` (direct access) | `8081` → container `8080` |
| `postgres` | `5432` |
| `redis` | internal only, no host port published |

## 10. Testing

- Backend: `dotnet test` (unit + integration, integration spins up real Postgres via
  Testcontainers); `dotnet test tests/Dashboard.UnitTests` for unit-only, no Docker needed.
- Frontend: `npm test` (Vitest), `npm run build` (vue-tsc typecheck + production build).

## 11. Current Implementation Status (as of 2026-07-15)

| Phase | Deliverable | Status |
|---|---|---|
| 1 | Spec approved | Done |
| 2 | Backend ingest (webhook + polling) + DB schema | Done |
| 3 | Frontend overview board + SignalR live updates | Done |
| 4 | Metrics views + Slack alerting | Partial — Slack deploy start/finish notifications done; metrics UI not built yet |
| 5 | Staging deploy + smoke test → production sign-off | Not started |

**Known gaps** (intentional, not bugs):
- GitHub OAuth login not implemented (section 10 of original spec)
- Run detail job/step breakdown not implemented — data model only stores run-level rows, not individual jobs/steps
- 90-day retention cleanup job not implemented

## 12. Origin & Divergence from Original Spec

This baseline was reverse-documented from the current codebase and README, cross-referenced with
the original design spec at `../plan.md` (SPEC v0.7, 2026-07-14). Notable divergences from that
original spec:

- **Project layering** — spec originally proposed `Dashboard.Api` / `Dashboard.Ingest` /
  `Dashboard.Core` / `Dashboard.Infrastructure`. Actual implementation uses
  `Dashboard.Domain` / `Dashboard.Infrastructure` / `Dashboard.Application.Shared` /
  `Dashboard.Application` (the team's standard layered template instead).
- **Reverse proxy** — spec proposed a standalone `nginx` service + `docker-compose.staging.yml`.
  Actual implementation folds proxying into the `frontend` container's own nginx (no separate
  nginx service, no staging compose file yet).
- **Auth** — spec calls for GitHub OAuth restricting login to org members; not yet implemented.

Going forward, this `architecture-001-baseline.md` document (not `../plan.md`) is the
source of truth for structure/technology decisions. Future changes that add new technology or
change structure get their own `architecture-{NNN}-{slug}.md` per the workflow in `CLAUDE.md`.
