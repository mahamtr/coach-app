# Roadmap

This roadmap turns the current product direction into an ordered implementation sequence.

## Phase 1. Foundation

1. Initialize the repository structure for:
   - `.NET 10` backend
   - `React Native` app for mobile and web
2. Establish the modular monolith boundaries in the backend.
3. Define shared primitives and module-facing contracts.
4. Set up local development basics:
   - environment configuration
   - PostgreSQL
   - object/blob storage strategy
   - migrations
   - background job infrastructure
5. Replace startup schema bootstrapping with EF Core code-first migrations.

## Phase 2. Core Domain Model

1. Implement `Identity` foundations:
   - users
   - athletes
   - auth skeleton
   - per-user tenancy resolution
   - future Supabase bearer-token integration seam
2. Implement `Planning` foundations:
   - goals
   - events
   - weekly availability
   - constraints and feedback capture
3. Define canonical entities for:
   - activities
   - wellness summaries
   - plans
   - workouts
   - sync state
   - source file metadata

## Phase 3. Connector Platform

1. Implement connector capability and adapter contracts.
2. Build the `Connectors` module around OAuth and sync state management.
3. Build the `Ingestion` pipeline:
   - backfill jobs
   - incremental sync jobs
   - retries
   - idempotent upserts
4. Add raw payload/file retention with PostgreSQL metadata plus object storage references.

## Phase 4. Garmin Integration

1. Implement Garmin account connection flow.
   - link Garmin to the signed-in app user
   - create athlete profile on first successful Garmin connect
2. Ingest Garmin wellness data into typed canonical models plus compact app-facing summaries.
3. Ingest Garmin activity data into Garmin-fidelity canonical headers plus typed sub-entities.
4. Store a single retained source file per activity:
   - prefer original/FIT
   - fallback to `TCX`
5. Add bounded one-year backfill plus hourly polling-based incremental sync.
6. Add sync observability and operator-friendly failure handling, including paused connector state.
7. Publish Garmin workouts by uploading and scheduling each workout individually from the weekly plan.

## Phase 5. Analytics Engine

1. Build the `Analytics` module.
2. Compute athlete daily snapshots and rolling summaries.
3. Add the first set of TrainingPeaks-style insights:
   - training load
   - fatigue/freshness-style metrics
   - compliance
   - PR/best-effort indexing
   - trend summaries
4. Expose analytics read models for app UI and planner consumption.

## Phase 6. Planning Engine

1. Build the `AthleteSnapshot`, `PlannerContext`, and `PlanArtifact` contracts.
2. Implement weekly plan generation inputs from:
   - analytics snapshots
   - goals
   - events
   - availability
   - subjective feedback
3. Add LLM orchestration for plan drafting.
4. Keep plan outputs structured and reviewable before any outbound publishing.

## Phase 7. Chat And Query Engine

1. Build the `Query` module with typed `QueryIntent` contracts.
2. Implement a safe query execution path over canonical data and analytics tables.
3. Add LLM query translation and explanation.
4. Ensure exact metric questions resolve through structured query execution rather than prompt-only reasoning.

## Phase 8. Publishing

1. Implement outbound Garmin publishing for structured workouts and training plans.
2. Add sync status, retry handling, and user-visible publishing state.
3. Keep publishing contracts generic enough for future connectors.

## Phase 9. React Native Product Surface

1. Build app shell and navigation.
2. Implement screens for:
   - onboarding
   - connector setup
   - calendar
   - analytics dashboard
   - workout detail
   - weekly planning review
   - chat
3. Add web-specific treatment where dense analytics views need it.

## Phase 10. Expansion Readiness

1. Generalize connector contracts for nutrition and other future data sources.
2. Identify where an internal MCP layer would help planner/chat orchestration.
3. Add RAG only for unstructured knowledge or notes if and when that becomes useful.
4. Split backend modules into separate services only if scale or team topology justifies it.
