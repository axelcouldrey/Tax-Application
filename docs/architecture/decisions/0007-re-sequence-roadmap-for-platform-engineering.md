# 0007. Re-Sequence The Roadmap For Platform Engineering

- **Status:** Accepted
- **Date:** 2026-11-28
- **Related:** [ROADMAP.md](../../../ROADMAP.md), epics #24 (Backend API),
  #56 (Containerization), #61 (Continuous Deployment), #81 (Security
  Hardening), #33 (Data Persistence), #41 (Authentication), #49 (Saved
  Scenarios)

## Context

The roadmap was written to learn application development. Its phases run in
this order: deeper domain tests, a backend API, a database, user accounts,
saved scenarios, and only then containerisation (Phase 6), CI/CD (Phase 7),
cloud infrastructure (Phase 8), observability (Phase 9) and security hardening
(Phase 10).

The project's learning goal has changed. It now focuses on platform
engineering: making a service production ready, running it on Kubernetes,
securing the delivery pipeline, and turning those practices into a reusable
"golden path" for new services. In the current order, that work starts only
after five phases of application features, which is months away.

Constraints:

- **Local first.** No cloud spend for now. Everything must run on a laptop
  with a local Kubernetes cluster (kind).
- **One person**, about 20 hours a week.
- **The backlog already exists.** Epics and sub-issues are open for every
  phase (#18 to #94), so a change of order should reuse them rather than
  throw them away.

## Considered Options

1. **Keep the current order:** no change to the roadmap or issues, and each
   phase builds on the last as originally designed. But platform skills come
   last, and much of the time goes into application features (registration,
   saved scenarios) that do not serve the new goal.
2. **Replace the roadmap with a new platform plan:** a clean plan built around
   the new goal. But it discards a structured backlog and the reasoning in the
   existing phases, and means closing or rewriting about 80 issues.
3. **Re-sequence the existing phases:** keep the phases and issues, change the
   order, and pull platform concerns into the first service that gets built.
   It reuses existing work and keeps the history, but the issue numbers no
   longer reflect the order of work.

## Decision

We will re-sequence the existing roadmap (option 3).

The backend API (Phase 2) becomes the first platform milestone, built as a
production-ready service from its first commit:

1. Write the OpenAPI contract first and lint it in CI.
2. Build the ASP.NET Core API against the contract, with health endpoints.
3. Add contract tests that prove the code matches the specification.
4. Containerise it (from Phase 6) as a hardened, non-root image.
5. Extend CI with image scanning, a software bill of materials and dependency
   scanning (from Phases 7 and 10).
6. Deploy it to a local Kubernetes cluster with a Helm chart that includes
   health probes, resource requests and limits, autoscaling, a pod disruption
   budget and network policy.
7. Add token validation and rate limiting.
8. Turn the result into a template, and use it to create a second service.

Data persistence (Phase 3), user accounts (Phase 4) and saved scenarios (Phase 5) move later. The database returns when backup and restore testing needs it.
The domain-testing issues (Phase 1) remain valid and become filler work
between larger steps.

We chose this over option 1 because platform skills are the goal and should
not wait behind application features. We chose it over option 2 because the
existing phases and issues still describe valid work. Only their order was
wrong for the new goal.

## Consequences

**Easier**

- Platform work starts immediately, on a real service rather than a toy
  example.
- Existing issues are reused, so the backlog and its history stay intact.
- Every later service inherits the production-readiness practices through
  the template, rather than having them added afterwards.

**Harder, and the trade-offs accepted**

- The API has no database at first, so it is stateless. That makes it easier
  to run on Kubernetes but leaves stateful concerns (backups, migrations)
  until later.
- Authentication starts as token validation only. Issuing tokens and user
  registration (#43, #44) are deferred.
- Issue numbers no longer follow the order of work. The roadmap and labels,
  not the issue numbers, define the sequence.
- Pulling security and deployment work forward makes the first API milestone
  much larger than the original Phase 2.

**Follow-up work**

- Update `ROADMAP.md` with the new order and a link to this ADR.
- Relabel or re-parent issues where their phase has moved.
- Start a learning log to record what was built and what broke at each step.
