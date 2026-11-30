# Course Waitlist Management

A minimal in-memory Python service implementing one course offering's enrollment, drop, prerequisite checks, and FIFO waitlist promotion. This follows the supplied assessment's CLI/service fallback; it intentionally has no frontend, database, authentication, or course catalog.

## Requirements
- Python 3.10+
- No third-party dependencies

## Run tests
From the project root:

```bash
python -m unittest discover -s tests -v
```

## Try the service
```bash
python
```
```python
from waitlist import CourseWaitlist

course = CourseWaitlist(capacity=1, eligible_learners={"learner-1", "learner-2"})
print(course.enroll("learner-1"))
print(course.enroll("learner-2"))
print(course.drop("learner-1"))
print(course.enrolled)
```

## Policy assumptions
- Prerequisites are checked before a learner is enrolled or waitlisted.
- Duplicate enrollment requests do not create duplicate records.
- Waitlist order is FIFO.
- If a waitlisted learner becomes ineligible before promotion, they remain in the queue; promotion scans forward and promotes the earliest currently eligible learner.
- The service is for one offering and stores state in memory. Restarting the process resets all state.

## Assessment deliverables
- `waitlist.py`: service implementation
- `tests/`: focused automated tests
- `DESIGN.md`: boundary, invariants, policy and concurrency notes
- `AI_USAGE.md`: prompt/use record and verification notes

## Limitations / follow-up risks
- In-memory state is lost on restart and is not shared across processes.
- The lock protects operations only within one Python process.
- Eligibility is supplied by the caller; no prerequisite graph or external student system is implemented.
- There is no HTTP API or user interface, intentionally matching the assessment scope.
