# Coach App

Coach App is an endurance-focused training planning application inspired by the core workflow of TrainingPeaks, without copying the brand.

The product combines two layers:

- A deterministic analytics platform that ingests athlete data, computes training insights, and supports exact historical queries.
- An LLM layer that uses those analytics plus user input to build weekly plans and power a conversational coaching/chat experience.

## Product Direction

The first version is for endurance athletes:

- Running
- Cycling
- Triathlon

The app should feel like a serious planning and analysis tool first, and an AI product second. The AI layer should improve planning, interpretation, and usability, but the system of record must remain structured, queryable, and auditable.

## Core Experience

The base app should cover the essential TrainingPeaks-style workflow:

- Athlete onboarding and profile setup
- Goal and event management
- Weekly availability and constraints
- Calendar-based training planning
- Workout library and structured workouts
- Activity and wellness ingestion from connected platforms
- Training load and recovery analytics
- Historical performance analysis
- Execution tracking and plan compliance

On top of that base, the app adds:

- AI-assisted weekly planning
- Conversational analytics over training history
- Adaptive plan revisions based on athlete state and user feedback

## Primary User Flows

### 1. Connect Athlete Data

Each app user creates their own account first, then connects Garmin. Later we can add additional connectors such as nutrition providers, other training platforms, wearables, or health systems.

### 2. Build Planner Context

The app combines:

- Imported training data
- Imported wellness/recovery data
- Athlete goals
- Event targets
- Weekly availability
- Subjective fatigue and readiness feedback
- Constraints such as injuries, travel, or preferences

### 3. Generate Weekly Plan

The planning engine uses deterministic athlete context plus the LLM to produce a structured weekly plan with workouts, rationale, and sync status.

### 4. Chat With The Data

The athlete can ask natural-language questions about their history and performance. The system should answer by querying structured data first, then using the LLM to explain the result.

Examples:

- Compare performance across contexts
- Explain recent training load
- Summarize compliance trends
- Suggest adjustments based on fatigue, sleep, or missed sessions

These chat answers must not rely on vague summaries alone when the answer depends on exact athlete metrics.

## Garmin Strategy

Garmin is the primary v1 connector and should support both inbound context and outbound publishing.

The current implementation uses Garmin Connect private endpoints modeled after the `python-garminconnect` flow rather than an official Garmin partner API. That means:

- inbound sync uses private Garmin Connect API routes
- auth is email/password plus MFA continuation
- hourly polling is the current sync model
- one source file per activity is retained, preferring original/FIT and falling back to `TCX`
- analytics remain app-derived from canonical activity and wellness data, not Garmin-native analytics

The connector currently stores Garmin session/token material in the app database for development velocity.
TODO: harden secrets-at-rest and broader compliance handling before wider production rollout.

## Identity And Tenancy

The API is now user-scoped rather than centered on a shared demo athlete.

- each mobile app user has their own local app user record
- each user is isolated from every other user's athlete, connector, plan, analytics, and publishing data
- the current placeholder auth flow is local email/password plus opaque bearer sessions stored in PostgreSQL
- the auth shape is intentionally temporary and designed to be replaced by Supabase-issued bearer tokens later
- athlete profiles are created on first successful Garmin connection, not at signup

`AthleteId` remains the internal tenant boundary across imported data and analytics, but it is owned by the app and linked to the signed-in user. Garmin external ids are persisted for reconciliation only.

Inbound use cases:

- Activity history
- Wellness and recovery context
- Heart-rate and intensity context
- Sleep and stress trends
- Detailed activity files for higher-fidelity analysis

Outbound use cases:

- Publish structured workouts
- Publish training plans
- Later publish routes/courses where useful

This product should not be modeled as a Garmin-only app. Garmin is the first connector, but the platform needs to remain connector-agnostic so it can later support nutrition and other domains without rewriting planning or analytics.

## Architecture Decisions

### Backend

The backend stack is:

- `.NET 10`
- `PostgreSQL`
- `EF Core` by default
- `Dapper` only for specialized analytics/read-model queries if needed

The backend should start as a modular monolith.

That means:

- One deployable backend application, not microservices
- Clear module boundaries
- In-process module communication
- Background processing for sync, imports, analytics recomputation, and publishing
- The option to split modules into separate services later if scale demands it

### Frontend

The client stack is:

- `React Native`
- `iOS`
- `Android`
- `Web`

React Native should cover all three platforms, with the expectation that some dense analytics views may need web-specific treatment.

## Why Not MCP As The Core Architecture

MCP can be useful later as an internal tool interface for planner and chat agents, but it should not be the primary Garmin integration strategy.

Reasons:

- The system needs durable longitudinal athlete state
- The system needs backfills, retries, sync state, and idempotent imports
- The system needs deterministic analytics and exact queryability
- The system needs outbound publishing workflows

Those are ingestion and application concerns, not just tool-calling concerns.

## Garmin v1 Implementation Notes

The current Garmin implementation is designed around these constraints:

- one Garmin account per signed-in user in v1
- one-year bounded backfill by default
- incremental hourly polling for recent activities and trailing wellness days
- chat and planning read only from canonical storage, never directly from Garmin
- weekly plan publishing is implemented by uploading and scheduling each workout individually in Garmin while the app remains the source of truth for the weekly plan concept

## Why Not RAG For Garmin Telemetry

RAG is not the right primary layer for athlete telemetry.

Garmin data is mostly structured, numeric, and time-based. The product needs:

- Exact metrics
- Deterministic trend computation
- Historical comparison
- Reproducible answers
- Auditable plan context

RAG can still be useful for:

- Coaching knowledge
- Notes
- Templates
- Methodology documents
- Future unstructured athlete context

But raw connector telemetry should live in normal storage plus deterministic feature computation.

## High-Level System Design

### Core Flow

1. Connect external account
2. Ingest source data
3. Normalize into canonical athlete data
4. Compute derived analytics and daily/rolling summaries
5. Expose structured query and planning interfaces
6. Let the LLM plan or explain using deterministic context
7. Publish workouts/plans back to partner platforms

### Backend Modules

- `Identity`
  - users, athletes, auth, future coach/team relationships
- `Connectors`
  - OAuth, token refresh, connector capabilities, sync state
- `Ingestion`
  - backfills, incremental sync, retries, raw payload/file retention
- `Activities`
  - canonical activities, workouts, laps, summaries, metadata
- `Wellness`
  - sleep, heart rate, stress, body battery, recovery summaries
- `Planning`
  - goals, events, availability, constraints, weekly plans
- `Analytics`
  - load/fatigue/freshness-style metrics, compliance, PRs, rolling summaries
- `Query`
  - typed analytics queries used by chat and insights
- `Publishing`
  - outbound sync of workouts/plans to Garmin and later other connectors
- `AI`
  - prompt orchestration, tool calling, weekly planning, chat explanation

### Module Communication

Modules should communicate in-process through narrow application contracts.

Use:

- Synchronous application calls for direct reads/writes
- In-process events for follow-up work
- Persisted background jobs for async workflows

Avoid:

- Microservice-style internal networking in v1
- Generic channel-based architecture for business workflows
- Direct table access across module boundaries where avoidable

## Canonical Product Contracts

These contracts define the product shape and should remain stable even as connectors expand.

### `ConnectorCapabilities`

Declares what a connector can read and write, for example:

- `health`
- `activities`
- `workouts`
- `plans`
- `nutrition`

### `ConnectorAdapter`

Expected operations:

- `authorize`
- `refreshAccess`
- `startBackfill`
- `syncIncremental`
- `handleWebhook`
- `publishWorkoutPlan`

### `AthleteSnapshot`

Structured planner input that combines:

- Athlete profile
- Recent wellness
- Recent training load
- Recovery/readiness proxies
- Goal context
- Constraints
- Connector freshness

### `PlannerContext`

The deterministic context sent into planning. This should include computed features and user-entered context, not raw Garmin payload dumps.

### `PlanArtifact`

Structured weekly plan output including:

- Scheduled workouts
- Targets
- Notes/rationale
- Publishing state

### `QueryIntent`

A typed analytics query contract used by chat. The LLM should translate user questions into query intents, the backend should execute them against normalized data, and the LLM should then explain the result.

## Data Storage Strategy

### PostgreSQL Is The Source Of Truth

PostgreSQL should store:

- Users and athletes
- Connector accounts and sync state
- Goals, events, availability, constraints
- Canonical activities and wellness records
- Derived analytics summaries
- Plans and workouts
- Planner runs and chat metadata

### Raw Source File Retention

Raw source files should still be retained in object/blob storage when available, especially for:

- `.FIT`
- `.GPX`
- `.TCX`

Reasons:

- Replay imports
- Improve parsers later
- Debug bad data
- Preserve higher-fidelity source data
- Audit imported records

PostgreSQL should store metadata and references to those blobs.

## LLM Behavior

### Weekly Planning

The weekly planner must use:

- Deterministic athlete snapshot
- User goals
- Event targets
- Weekly availability
- Subjective feedback
- Constraints such as travel, injuries, or preferences

The LLM is responsible for proposing and explaining a plan. Safety constraints, structured outputs, and system state should remain deterministic.

### Chat

Chat should be query-first.

That means:

- The user asks a natural-language question
- The LLM translates it into a safe typed query
- The backend executes the query against structured data
- The LLM explains the answer in plain language

The LLM should not invent or estimate exact athlete metrics when structured data can answer the question directly.

## Future Connector Strategy

The first non-training extension should be a nutrition connector.

That means the architecture must avoid hard-coding training-only assumptions into connector capability design. Planning should eventually combine:

- Training context
- Recovery context
- Nutrition context
- Event context
- Athlete feedback

without requiring a backend redesign.

## Initial Build Priorities

The first implementation milestones should be:

1. Product and system scaffolding
2. Modular monolith backend foundation
3. Garmin connector and ingestion pipeline
4. Canonical activity/wellness model
5. Analytics engine and snapshots
6. Weekly planning flow
7. Chat query engine
8. Garmin publishing
9. Nutrition-ready connector expansion

See [roadmap.md](/Users/maai/Documents/GitHub/coach-app/roadmap.md) for the ordered implementation plan.

## Repository Docs

- [AGENTS.md](/Users/maai/Documents/GitHub/coach-app/AGENTS.md): implementation guardrails and working agreements for future contributors/agents
- [roadmap.md](/Users/maai/Documents/GitHub/coach-app/roadmap.md): ordered execution plan

## Scaffold Status

The repository now includes a full product scaffold with real seeded APIs and a multi-screen React Native web/mobile shell:

- A modular monolith `.NET 10` API under [apps/api](/Users/maai/Documents/GitHub/coach-app/apps/api)
- An `Expo` + `React Native` UI under [apps/ui](/Users/maai/Documents/GitHub/coach-app/apps/ui)
- Feature-based UI modules for:
  - dashboard
  - calendar
  - workout detail
  - activity detail
  - analytics
  - plan review
  - chat
  - goals and events
  - availability and constraints
  - connectors
  - profile and settings
- `docker compose` local development with API, UI, PostgreSQL, and `MinIO`
- Seeded demo data for athlete profile, goals, events, availability, workouts, completed activities, wellness, analytics snapshots, connector state, publishing jobs, and chat
- Placeholder configuration for Garmin and OpenAI via environment variables only
- Local Playwright E2E coverage for the main web flows

Auth is intentionally left as a later addition.

## Canonical Data And Provenance

The scaffold uses explicit provenance categories:

- `Imported`: direct connector/API data such as Garmin activity and wellness summaries
- `FileDerived`: deterministic parsing/extraction from raw `.FIT`, `.GPX`, or `.TCX` files
- `AppDerived`: analytics, readiness, planning state, and other product-owned computations

UI and API scaffolding should bind to canonical app contracts, not raw Garmin payload shapes.

## Local Development

1. Copy [.env.example](/Users/maai/Documents/GitHub/coach-app/.env.example) to `.env`
2. Start the stack with `docker compose up --build`
3. Open the API at `http://localhost:8080`
4. Open the UI on `http://localhost:18081`
5. Watch the `ui` container logs for the Expo QR code and scan it with Expo Go

Notes:

- The UI container runs `expo start --tunnel`, so the QR code is intended for device testing through Expo Go.
- The API uses EF Core code-first migrations for schema lifecycle in normal startup.
- Demo data is opt-in only when `SEED_DEMO_DATA=true`.
- Normal startup does not create a shared demo athlete automatically.
- Garmin and OpenAI credentials remain unset until you provide them in `.env`.

## Validation

Use these commands as the local gate for future UI changes:

1. `docker compose up --build -d`
2. `npm --prefix apps/ui test`
3. `npm run e2e`

The Playwright suite in [tests/e2e/app.spec.js](/Users/maai/Documents/GitHub/coach-app/tests/e2e/app.spec.js) is the required browser-level regression check for UI work in this repository.
It covers both the wide web shell and a compact phone-sized viewport so mobile-oriented layout regressions are caught earlier.
