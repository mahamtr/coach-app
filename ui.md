# UI Plan

This document captures the initial UI structure for Coach App so the product can be designed later without losing the architecture and product decisions already made.

The app should feel like a serious endurance planning and analytics product first, with AI as an added layer rather than the entire interface.

## Product UX Principles

- The core experience should feel close to a TrainingPeaks-style planning and analytics app.
- Planning, analytics, and execution review should come before AI novelty.
- The UI should work across `iOS`, `Android`, and `web` with `React Native`.
- Dense analytics views may require web-specific layout treatment.
- AI should be embedded into existing workflows rather than isolated in a novelty screen.

## Primary Navigation

### Mobile

Use bottom-tab navigation for the primary product areas:

- `Home`
- `Calendar`
- `Analytics`
- `Chat`
- `More`

### Web

Use a left sidebar with the same primary navigation:

- `Home`
- `Calendar`
- `Analytics`
- `Chat`
- `More`

This allows the app to feel native on mobile while supporting a more desktop-like analytics workflow on web.

## Primary Screens

### 1. Dashboard

Purpose:

- Give the athlete an immediate view of their current training state, upcoming work, and notable changes.

Key content:

- Today card
- Next workout card
- Current week summary
- Readiness/recovery summary
- Recent training load summary
- Goal or event countdown
- Missed/completed workout summary
- AI planning prompt or suggestion card

### 2. Calendar

Purpose:

- Serve as the primary planning surface.

Key content:

- Day / week / month switch
- Planned workout cards inside each day
- Completed workout markers
- Rest and availability indicators
- Event markers
- Weekly totals
- Filters by sport, status, and date range

Desired interactions:

- Open workout
- Move or reschedule workout
- Duplicate workout
- Review planned versus completed state

### 3. Workout Detail

Purpose:

- Show a planned workout as a structured object, not just free text.

Key content:

- Workout title
- Sport type
- Duration and distance targets
- Load target or session difficulty target
- Zone targets
- Structured interval blocks
- Notes and instructions
- Publishing state

Primary actions:

- Edit
- Duplicate
- Move
- Delete
- Push to Garmin

### 4. Activity Detail

Purpose:

- Review completed training and compare execution to plan.

Key content:

- Activity summary header
- Planned versus actual comparison
- Power, heart rate, pace, cadence, or speed charts as applicable
- Elevation profile
- Splits or laps
- Weather summary
- Compliance/execution summary
- AI explanation panel

### 5. Analytics

Purpose:

- Surface the core TrainingPeaks-style analysis layer.

Key content:

- Fitness/fatigue/freshness-style charts
- Weekly and monthly volume trends
- Distribution by sport
- Zone distribution
- PR or best-effort views
- Sleep and wellness trends
- Goal progress summaries

Filtering controls:

- Date range
- Sport
- Metric family

### 6. Plan Review

Purpose:

- Let the athlete review and approve AI-generated weekly planning before it becomes the working plan.

Key content:

- Weekly plan summary
- Key workout rationale
- Recovery balance summary
- Warning or conflict indicators
- Suggested modifications
- Regenerate or adjust controls

Primary actions:

- Approve plan
- Regenerate
- Adjust load
- Edit individual workouts

### 7. Chat

Purpose:

- Give the athlete a natural-language interface over structured analytics and planning.

Key content:

- Conversation thread
- Suggested prompts
- Inline insight/result cards
- Linked activities, workouts, or charts
- Plan-adjustment shortcuts

Examples of use:

- Explain current fatigue
- Compare blocks or periods
- Summarize compliance
- Adjust this week based on athlete feedback

### 8. Goals And Events

Purpose:

- Let the athlete define why they are training and what they are targeting.

Key content:

- Goal list
- Event list
- Event priority
- Goal targets
- Milestones

### 9. Availability And Constraints

Purpose:

- Capture the user input that planning needs beyond imported activity data.

Key content:

- Weekly training availability
- Preferred training windows
- Rest day preferences
- Travel blocks
- Injury notes
- Equipment access
- Freeform planning notes

### 10. Connectors

Purpose:

- Manage data sources and sync health.

Key content:

- Garmin connection
- Connection status
- Last sync time
- Capability view
- Error and retry state
- Future connector list

### 11. Profile And Settings

Purpose:

- Manage athlete metadata, app preferences, and account configuration.

Key content:

- Athlete profile
- Units and zones
- Notification preferences
- LLM/chat preferences later
- Privacy and data controls

## Core Reusable Components

These components should become the initial design system inventory.

### Data Display

- `MetricCard`
- `TrendCard`
- `InsightCard`
- `ChartPanel`
- `SummaryRow`
- `StatBadge`
- `SyncStatusBadge`

### Planning Components

- `WorkoutCard`
- `WorkoutIntervalList`
- `WorkoutTargetPill`
- `PlanReviewCard`
- `CalendarDayCell`
- `CalendarWorkoutChip`
- `WeeklyTotalsBar`

### Athlete Context Components

- `ReadinessCard`
- `SleepSummaryCard`
- `GoalCard`
- `EventCard`
- `AvailabilityBlock`
- `ConstraintNoteCard`

### Connector Components

- `ConnectorCard`
- `ConnectorStatusPanel`
- `SyncErrorBanner`
- `CapabilityList`

### AI Components

- `AiSuggestionCard`
- `AiRationalePanel`
- `ChatMessageBubble`
- `ChatInsightCard`
- `PromptSuggestionChip`

### Common UI Components

- `FilterBar`
- `SegmentedControl`
- `DateRangePicker`
- `SportChip`
- `StatusBadge`
- `SectionHeader`
- `EmptyState`
- `ErrorState`
- `LoadingState`

## Important Widgets

These are likely to appear repeatedly across the app:

- Today / next workout
- Current week summary
- Training load summary
- Recovery/readiness summary
- Sleep trend
- Compliance summary
- Goal countdown
- Recent performance highlights
- Plan status
- Connector sync freshness

## Information Hierarchy

The product should be designed around four major pillars:

- `Calendar`
- `Workout and Activity Detail`
- `Analytics`
- `Chat`

These form the backbone of the product:

- `Calendar` is the planning center
- `Workout/Activity Detail` is the execution and review layer
- `Analytics` is the insight engine
- `Chat` is the natural-language interface over the same system

## Recommended V1 Screen Order

If the UI is designed incrementally, prioritize screens in this order:

1. Dashboard
2. Calendar
3. Workout Detail
4. Activity Detail
5. Analytics
6. Plan Review
7. Chat
8. Connectors
9. Goals And Events
10. Availability And Constraints
11. Profile And Settings

## Design Notes For Later

- Keep AI embedded into planning and analytics flows rather than building the entire app around chat.
- Avoid making the product look like a generic wellness app.
- The app should feel useful even if the AI layer is temporarily unavailable.
- Analytics views on web can be denser and more dashboard-like than mobile.
- Calendar and workout detail design quality will likely define the product feel more than the chat surface.
