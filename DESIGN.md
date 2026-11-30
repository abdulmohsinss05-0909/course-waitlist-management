# Design Specification

## Scope and service boundary

The implementation covers one course offering: enroll, drop, and promote from a FIFO waitlist. `CourseWaitlistService` owns the state transitions. ASP.NET Core Minimal API endpoints are a thin transport layer and do not contain business rules.

## Data model and API

The service maintains:
- A fixed capacity for the offering.
- An ordered list of enrolled learner IDs.
- An ordered list of waitlist entries.
- A case-insensitive map of each known learner's current prerequisite status.

Endpoints:
- `POST /api/course/enroll` — learner ID and prerequisite status.
- `DELETE /api/course/enroll/{learnerId}` — drop an enrolled learner.
- `GET /api/course` — current capacity, enrolled learners, waitlist, and open seats.
- `PUT /api/course/learners/{learnerId}/prerequisites` — update a known enrolled/waitlisted learner's eligibility, enabling the promotion rule to be exercised.

## Invariants

1. Enrolled count never exceeds capacity.
2. A learner appears at most once across enrolled and waitlisted collections (case-insensitive IDs).
3. Only learners whose prerequisite status is satisfied can initially enroll or enter the waitlist.
4. A learner is promoted only if currently eligible.
5. A successful drop removes exactly one enrolled learner and triggers at most one promotion.
6. Invalid or repeated drops do not alter state.

## Waitlist and prerequisite policy

Eligible learners join the tail of the queue. The queue preserves arrival order. On a drop, the service scans from the front and promotes the earliest learner whose current prerequisite status is satisfied. A learner who has become ineligible remains in their original queue position and is skipped for that promotion; later eligible learners may be promoted. The ineligible learner can become eligible later and will retain their original queue position for a subsequent opening.

## Concurrency and persistence

A single private lock protects each state transition and status snapshot. This makes enrollment/drop/promotion atomic within this single process and prevents concurrent requests from exceeding capacity. The implementation intentionally uses in-memory collections because the assessment permits an in-memory fallback when no starter persistence model is supplied. State is not durable across restarts and this lock does not coordinate multiple application instances.

## Assumptions and tradeoffs

- One offering is represented by one singleton service instance.
- Learner IDs are trimmed and compared case-insensitively.
- Prerequisite evaluation is represented by a boolean supplied by the caller; an actual registration system would query an authoritative prerequisite service.
- The API returns HTTP 200 for enrollment, 202 for waitlisting, 409 for duplicates, 422 for prerequisite rejection, and 400/404 for invalid or missing operations.
- No frontend, database, authentication, payment, catalog, or deployment features are added because the assessment explicitly excludes them.
