# AI-Assisted Engineering Use Record

> Candidate: complete this record truthfully before submission. This file is a starter record, not proof of independent verification.

## Activity
Used an AI assistant to help decompose the supplied course-waitlist requirements into a small service boundary, explicit state invariants, edge cases, and a focused test plan.

## Prompt used
"Implement a bounded in-memory course enrollment and FIFO waitlist service. Support enrollment, dropping, prerequisite checks, duplicate protection, and promotion of the earliest eligible waitlisted learner. Define what happens when a waitlisted learner becomes ineligible. Include focused tests, a design specification, run instructions, and limitations."

## AI contribution and review
- Suggested a minimal in-memory service because no starter project was provided in the supplied materials.
- Suggested an explicit policy: retain ineligible waitlisted learners and scan forward for the earliest currently eligible learner.
- Suggested a process-local lock and tests for capacity, duplicates, FIFO promotion, prerequisite failure, and repeated drops.
- Candidate review status: **Review required**. Read the implementation, verify that the behavior matches your understanding, and record any edits or rejected suggestions below.

## Verification evidence
Run:

```bash
python -m unittest discover -s tests -v
```

Record the actual result and date after running locally:
- Test result: TODO — run and record actual output.
- Manual review performed: TODO.
- Changes made after AI output: TODO.
- Suggestions rejected or edited, with reasons: TODO.

Do not submit this record with TODOs. The assessment asks for candid evidence of AI contribution and independent verification.
