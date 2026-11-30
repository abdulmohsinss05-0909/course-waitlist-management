# Design Specification

## Service boundary
`CourseWaitlist` owns one offering's enrollment list, waitlist, capacity, eligibility set, and operations to enroll, drop, and promote. It is an in-memory service with no frontend or external integrations.

## Data model
- `capacity`: non-negative integer.
- `eligible`: set of learner IDs that currently satisfy the prerequisite rule.
- `enrolled`: ordered list of enrolled learner IDs.
- `waitlist`: ordered list of waitlisted learner IDs.
- `Result`: structured outcome with success flag, code, message, and optional learner ID.

## Invariants
1. Enrolled count never exceeds capacity.
2. A learner appears at most once across enrolled and waitlisted collections.
3. Only currently eligible learners can be newly enrolled or waitlisted.
4. A promotion only selects a currently eligible learner.
5. Promotion chooses the earliest eligible learner in queue order.
6. A drop for a learner not enrolled does not mutate state.

## Prerequisite and waitlist assumptions
Prerequisites are checked before initial enrollment/waitlisting. If a learner already waiting becomes ineligible, they remain in the queue. When a seat opens, the service scans from the front, skips ineligible learners without removing them, and promotes the earliest currently eligible learner. This policy is deterministic and consistently applied.

## Concurrency and persistence
All state reads and mutations use a re-entrant lock, making operations atomic within a single process. The assessment starter was not supplied, so this fallback uses in-memory storage. The lock does not provide multi-process or durable transaction guarantees; a database-backed implementation would need a transaction/row lock or equivalent concurrency control.

## API behavior
- `enroll(id)`: returns `ENROLLED`, `WAITLISTED`, `ALREADY_ENROLLED`, `ALREADY_WAITLISTED`, `PREREQUISITE_FAILED`, or `INVALID_LEARNER`.
- `drop(id)`: returns `DROPPED`, `DROPPED_AND_PROMOTED`, `NOT_ENROLLED`, or `INVALID_LEARNER`.
- `set_eligibility(id, bool)`: updates current prerequisite status.
- `enrolled`, `waitlist`, `available_seats`: read-only snapshots.
