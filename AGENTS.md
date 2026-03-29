# AGENTS

This repository is for an AI-assisted endurance training platform with Garmin-based analytics, planning, and conversational coaching.

Any agent or contributor working in this repository should preserve the product and architecture decisions below.

## Product Guardrails

- The product is endurance-first: running, cycling, and triathlon.
- The base experience should feel like a serious planning and analytics platform before it feels like an AI toy.
- The AI layer augments planning and interpretation; it does not replace deterministic analytics or exact querying.
- Garmin is the primary v1 connector, but the system must remain connector-agnostic.
- Nutrition is the first planned non-training connector, so connector contracts must not assume training-only data forever.

## Architecture Guardrails

- Backend stack: `.NET 10`
- Frontend stack: `React Native` for `iOS`, `Android`, and `web`
- Backend architecture: `modular monolith`
- Primary database: `PostgreSQL`
- Default ORM/data access: `EF Core`
- Use `Dapper` only for read-heavy analytics queries when necessary

Do not introduce microservices, message brokers, or a service mesh in the initial implementation.

## AI Guardrails

- Do not use MCP as the primary Garmin integration architecture.
- Do not use RAG as the primary telemetry storage/query layer.
- Use LLMs on top of deterministic athlete data, derived analytics, and typed query interfaces.
- Chat must be query-first for exact athlete-history questions.
- Weekly planning must consume structured athlete context and user input, not raw connector payloads.

## Module Guardrails

The backend should evolve around these modules:

- `Identity`
- `Connectors`
- `Ingestion`
- `Activities`
- `Wellness`
- `Planning`
- `Analytics`
- `Query`
- `Publishing`
- `AI`

Cross-module communication should use:

- Narrow public application contracts for synchronous access
- In-process events for follow-up reactions
- Persisted background jobs for async processing

Avoid direct cross-module database coupling where possible.

## Data Guardrails

PostgreSQL is the system of record for:

- transactional app data
- canonical imported connector data
- derived analytics snapshots
- planning/chat metadata

Retain raw source files in object/blob storage when available, especially `.FIT`, `.GPX`, and `.TCX`.

Do not build planning or chat directly on top of raw payload storage.

## Planning And Querying Principles

- Keep athlete-facing answers correct before making them broad.
- Use deterministic calculations for exact metrics and comparisons.
- Let the LLM translate, explain, summarize, and plan.
- Keep planner inputs compact, structured, and auditable.
- Prefer canonical models and derived snapshots over prompting with large unbounded histories.

## Documentation Expectations

If implementation changes the product shape, connector model, module boundaries, or planning/query approach:

- update [README.md](/Users/maai/Documents/GitHub/coach-app/README.md)
- update [roadmap.md](/Users/maai/Documents/GitHub/coach-app/roadmap.md) if milestones or priorities shift
- add or update focused docs only when the README becomes too dense

## Current Priority

The next implementation work should follow the ordered tasks in [roadmap.md](/Users/maai/Documents/GitHub/coach-app/roadmap.md).

