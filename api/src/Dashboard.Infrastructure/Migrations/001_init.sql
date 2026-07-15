-- SPEC section 5: Data Model (PostgreSQL)

CREATE TABLE IF NOT EXISTS workflow_runs (
    id            BIGINT NOT NULL,
    repo          TEXT NOT NULL,
    workflow_name TEXT NOT NULL,
    run_number    INT NOT NULL,
    run_attempt   INT NOT NULL DEFAULT 1,
    branch        TEXT,
    commit_sha    TEXT,
    actor         TEXT,
    event         TEXT,
    status        TEXT NOT NULL,
    conclusion    TEXT,
    started_at    TIMESTAMPTZ,
    completed_at  TIMESTAMPTZ,
    duration_sec  INT GENERATED ALWAYS AS
                  (EXTRACT(EPOCH FROM (completed_at - started_at))::INT) STORED,
    created_at    TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at    TIMESTAMPTZ NOT NULL DEFAULT now(),
    PRIMARY KEY (id, run_attempt)
);

CREATE INDEX IF NOT EXISTS idx_runs_repo_status ON workflow_runs (repo, status);
CREATE INDEX IF NOT EXISTS idx_runs_completed   ON workflow_runs (completed_at DESC);

CREATE TABLE IF NOT EXISTS tracked_repos (
    repo        TEXT PRIMARY KEY,
    enabled     BOOLEAN NOT NULL DEFAULT true,
    added_by    TEXT,
    added_at    TIMESTAMPTZ NOT NULL DEFAULT now()
);
