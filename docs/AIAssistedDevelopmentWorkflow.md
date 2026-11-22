# AI-Assisted Development Workflow

## Overview

This workflow is designed for AI-assisted software development using multiple AI roles:

| Role | Tool / Model |
|------|--------------|
| Product Analyst | Gemini / Qwen |
| Software Architect | Qwen |
| Builder / Developer | Abacus |
| Reviewer | Qwen |
| Chief Architect | Human |

The goal is to create consistent, maintainable projects with minimal AI hallucinations and maximum context preservation.

---

## Phase 1 — Create `APP_CONTEXT.md`

### Purpose

Define **what** the application is, **why** it exists, **who** will use it, **what** business problem it solves, and **what** features are planned.

**At this stage:**
- No source code yet
- No architecture yet
- No implementation details yet

### Prompt

> Act as a Senior Product Analyst.
>
> I am starting a new software project.
>
> Create an initial `APP_CONTEXT.md`.
>
> The goal is to document:
> - What we are building
> - Why we are building it
> - Who the users are
> - What problems it solves
> - What features are planned
>
> **Do NOT generate:**
> - Architecture
> - Folder structures
> - Source code
> - Database schemas
> - API endpoints
>
> **Include:**
>
> ```markdown
> # Application Context
>
> ## Project Identity
> - Project Name
> - Description
> - Business Problem
> - Target Users
> - Success Criteria
>
> ## User Roles
>
> ## Core Features
>
> ## Functional Requirements
>
> ## Non-Functional Requirements
>
> ## Business Rules
>
> ## Technology Preferences
>
> ## Non-Goals
>
> ## Risks
>
> ## Assumptions
> ```
>
> Output `APP_CONTEXT.md` only.

---

## Phase 2 — Create `ARCHITECTURE.md`

### Purpose

Define **how** the application will be built: architectural boundaries, dependency rules, coding standards, testing strategy, and extension guidelines.

### Prompt

> Read `APP_CONTEXT.md`.
>
> Act as a Principal Software Architect.
>
> Create `ARCHITECTURE.md`.
>
> Define:
> - System architecture
> - Dependency rules
> - Layer responsibilities
> - Folder structure
> - Coding conventions
> - Testing strategy
> - Security strategy
> - Extension guidelines
> - AI development rules
>
> Preserve simplicity.
>
> Output `ARCHITECTURE.md` only.

---

## Phase 3 — Create `DEVELOPMENT_PLAN.md`

### Purpose

Break implementation into phases with objectives, features, dependencies, and estimated complexity.

### Prompt

> Read:
> - `APP_CONTEXT.md`
> - `ARCHITECTURE.md`
>
> Create `DEVELOPMENT_PLAN.md`.
>
> Break the project into phases. For each phase include:
> - Objective
> - Features
> - Dependencies
> - Estimated complexity
>
> Arrange implementation in logical order.
>
> Output `DEVELOPMENT_PLAN.md` only.

---

## Phase 4 — Create `FEATURE_SPEC.md`

### Purpose

Create implementation-ready requirements for a single feature.

### Prompt

> Read:
> - `APP_CONTEXT.md`
> - `ARCHITECTURE.md`
> - `DEVELOPMENT_PLAN.md`
>
> Create `FEATURE_SPEC.md` for:
> **[FEATURE NAME]**
>
> Include:
>
> ```markdown
> # Purpose
>
> # Requirements
>
> # User Stories
>
> # Acceptance Criteria
>
> # Business Rules
>
> # UI Changes
>
> # Database Changes
>
> # API Changes
>
> # Security Requirements
>
> # Validation Rules
>
> # Risks
>
> # Testing Requirements
> ```
>
> Do not write code.
>
> Output `FEATURE_SPEC.md` only.

---

## Phase 5 — Implementation

### Purpose

Implement a single feature following the architecture and feature spec.

### Prompt

> Read:
> - `APP_CONTEXT.md`
> - `ARCHITECTURE.md`
> - `FEATURE_SPEC.md`
>
> Implement the feature.
>
> **Rules:**
> - Follow architecture
> - Reuse existing patterns
> - Make smallest safe change
> - Do not introduce new architecture
> - Do not invent requirements
>
> List files changed.
> Explain implementation decisions.
> Run validation if possible.

---

## Phase 6 — Code Review

### Purpose

Review implementation quality against architecture and spec.

### Prompt

> Review the implementation.
>
> Read:
> - `APP_CONTEXT.md`
> - `ARCHITECTURE.md`
> - `FEATURE_SPEC.md`
>
> Analyze:
> - Bugs
> - Security issues
> - Architecture violations
> - Inconsistencies
> - Missing tests
> - Technical debt
>
> Rate implementation from 1–10.
> Provide recommendations.

---

## Phase 7 — Generate `PROJECT_INVENTORY.md`

### Purpose

Create a factual repository inventory after major milestones, refactors, or project completion.

**Useful after:**
- Major milestone
- Major refactor
- Project completion

### Prompt

> Inspect this repository and create a factual project inventory.
>
> **This is a READ-ONLY task.** Do not modify files.
>
> Inspect:
> - Source code
> - Configuration
> - Database
> - Services
> - Components
> - Tests
> - Build scripts
> - Documentation
>
> Generate `PROJECT_INVENTORY.md`.
>
> Include:
> - Repository structure
> - Domain concepts
> - Workflows
> - Important files
> - Feature-to-file mapping
> - Technical debt
> - Architecture observations
>
> Use only verified repository facts.
>
> Output `PROJECT_INVENTORY.md` only.

---

## Phase 8 — Update `APP_CONTEXT.md`

### Purpose

Merge repository knowledge back into `APP_CONTEXT.md`, turning it into:
- Business Context
- Repository Inventory
- Knowledge Base

### Prompt

> Read:
> - Existing `APP_CONTEXT.md`
> - `PROJECT_INVENTORY.md`
>
> Update `APP_CONTEXT.md`.
>
> Preserve:
> - Business context
> - User roles
> - Features
>
> Add verified repository knowledge:
> - Repository structure
> - Domain concepts
> - Workflows
> - Important files
> - Responsibility mapping
> - Technical debt
> - Development commands
>
> Do not invent functionality.
>
> Output updated `APP_CONTEXT.md` only.

---

## Phase 9 — Generate Feature-to-File Map

### Purpose

Answer questions like:
- Which file handles authentication?
- Which file changes the threshold?
- Which file triggers notifications?

…without scanning the entire repository.

### Prompt

> Read the repository.
>
> Create a Feature-to-File Map.
>
> For every major feature include:
> - Feature Name
> - UI Files
> - Business Logic Files
> - Persistence Files
> - Configuration Files
> - Tests
>
> **Example:**
>
> ```markdown
> ### Battery Threshold
>
> **UI:**
> - Home.razor
>
> **Business Logic:**
> - ReminderStateService.cs
>
> **Persistence:**
> - DatabaseService.cs
>
> **Configuration:**
> - AppSettings.cs
>
> **Tests:**
> - ReminderStateServiceTests.cs
> ```
>
> Output markdown only.

---

## Final Workflow

```mermaid
graph TD
    A[Idea] --> B[APP_CONTEXT.md]
    B --> C[ARCHITECTURE.md]
    C --> D[DEVELOPMENT_PLAN.md]
    D --> E[FEATURE_SPEC.md]
    E --> F[Implementation]
    F --> G[Code Review]
    G --> H[PROJECT_INVENTORY.md]
    H --> I[Update APP_CONTEXT.md]
    I --> J[Feature-to-File Map]
```

### Golden Rule

| Document | Purpose |
|----------|---------|
| `APP_CONTEXT.md` | **What** are we building? |
| `ARCHITECTURE.md` | **How** should we build it? |
| `FEATURE_SPEC.md` | **What exactly** are we implementing? |
| `PROJECT_INVENTORY.md` | **What actually exists?** |
| `FEATURE_TO_FILE_MAP.md` | **Where** is it implemented? |

---

This workflow keeps AI assistants aligned, reduces hallucinations, and preserves project knowledge across the entire development lifecycle. 🚀