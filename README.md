# Course Waitlist Management (.NET 10)

A deliberately small, in-memory implementation of the course enrollment, drop, and FIFO waitlist-promotion slice described in the assessment. It is an ASP.NET Core Minimal API backed by a thread-safe service; it does not attempt to build a complete registration platform.

## Requirements
- .NET 10 SDK

## Run
```bash
dotnet restore
dotnet run --project src/CourseWaitlist.Api
```

The API listens on the URL printed by ASP.NET Core. The default course capacity is `2`; override it with `Course__Capacity`, for example:

```bash
Course__Capacity=1 dotnet run --project src/CourseWaitlist.Api
```

## API examples

Enroll (prerequisites satisfied):
```bash
curl -X POST http://localhost:5000/api/course/enroll \
  -H 'Content-Type: application/json' \
  -d '{"learnerId":"learner-101","prerequisitesSatisfied":true}'
```

View enrollment and queue state:
```bash
curl http://localhost:5000/api/course
```

Drop an enrolled learner (the next eligible learner is promoted automatically):
```bash
curl -X DELETE http://localhost:5000/api/course/enroll/learner-101
```

Update a learner's prerequisite status to model a change while waiting:
```bash
curl -X PUT http://localhost:5000/api/course/learners/learner-102/prerequisites \
  -H 'Content-Type: application/json' \
  -d '{"prerequisitesSatisfied":false}'
```

The prerequisite update endpoint is included to make the documented promotion policy observable in this prototype; it is not a full prerequisite-management subsystem.

## Run tests
```bash
dotnet test CourseWaitlist.sln
```

Tests cover available/full capacity, prerequisite failure, duplicate requests, FIFO promotion, an ineligible learner in the queue, invalid/repeated drops, negative capacity, and concurrent enrollment requests.

## Scope and limitations
- One course offering only; capacity is configured at startup.
- In-memory state is lost when the process stops or restarts.
- The API accepts the prerequisite result as input; it does not integrate with a course catalog or prerequisite service.
- No authentication, persistence, frontend, deployment, or multi-term registration is included, as these are outside the assessment scope.
