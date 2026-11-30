"""In-memory course enrollment and FIFO waitlist service."""
from dataclasses import dataclass
from threading import RLock
from typing import Iterable


@dataclass(frozen=True)
class Result:
    ok: bool
    code: str
    message: str
    learner_id: str | None = None


class CourseWaitlist:
    """
    One-offering enrollment service.

    Policy: prerequisites are checked before enrollment or waitlisting.
    An ineligible learner is never added. If a learner already on the
    waitlist becomes ineligible before promotion, they remain in queue;
    promotion scans forward and selects the earliest currently eligible
    learner. Queue order among remaining learners is preserved.
    """

    def __init__(self, capacity: int, eligible_learners: Iterable[str] = ()):
        if not isinstance(capacity, int) or isinstance(capacity, bool) or capacity < 0:
            raise ValueError("capacity must be a non-negative integer")
        self.capacity = capacity
        self._eligible = set(eligible_learners)
        self._enrolled: list[str] = []
        self._waitlist: list[str] = []
        self._lock = RLock()

    @property
    def enrolled(self) -> tuple[str, ...]:
        with self._lock:
            return tuple(self._enrolled)

    @property
    def waitlist(self) -> tuple[str, ...]:
        with self._lock:
            return tuple(self._waitlist)

    @property
    def available_seats(self) -> int:
        with self._lock:
            return self.capacity - len(self._enrolled)

    def set_eligibility(self, learner_id: str, eligible: bool) -> None:
        """Update prerequisite status, allowing eligibility to change over time."""
        self._validate_id(learner_id)
        with self._lock:
            if eligible:
                self._eligible.add(learner_id)
            else:
                self._eligible.discard(learner_id)

    @staticmethod
    def _validate_id(learner_id: str) -> bool:
        return isinstance(learner_id, str) and bool(learner_id.strip())

    def enroll(self, learner_id: str) -> Result:
        if not self._validate_id(learner_id):
            return Result(False, "INVALID_LEARNER", "A non-empty learner ID is required.")
        with self._lock:
            if learner_id in self._enrolled:
                return Result(True, "ALREADY_ENROLLED", "Learner is already enrolled.", learner_id)
            if learner_id in self._waitlist:
                return Result(True, "ALREADY_WAITLISTED", "Learner is already on the waitlist.", learner_id)
            if learner_id not in self._eligible:
                return Result(False, "PREREQUISITE_FAILED", "Learner does not satisfy prerequisites.", learner_id)
            if len(self._enrolled) < self.capacity:
                self._enrolled.append(learner_id)
                return Result(True, "ENROLLED", "Enrollment successful.", learner_id)
            self._waitlist.append(learner_id)
            return Result(True, "WAITLISTED", "Course is full; learner added to waitlist.", learner_id)

    def drop(self, learner_id: str) -> Result:
        if not self._validate_id(learner_id):
            return Result(False, "INVALID_LEARNER", "A non-empty learner ID is required.")
        with self._lock:
            if learner_id not in self._enrolled:
                if learner_id in self._waitlist:
                    return Result(False, "NOT_ENROLLED", "Learner is waitlisted, not enrolled.", learner_id)
                return Result(False, "NOT_ENROLLED", "Learner is not enrolled.", learner_id)

            self._enrolled.remove(learner_id)
            promoted = self._promote_one()
            if promoted:
                return Result(True, "DROPPED_AND_PROMOTED",
                              f"Learner dropped; {promoted} promoted from the waitlist.", learner_id)
            return Result(True, "DROPPED", "Learner dropped; no eligible waitlisted learner was available.", learner_id)

    def _promote_one(self) -> str | None:
        # Scan in FIFO order; retain currently ineligible learners in place.
        for index, candidate in enumerate(self._waitlist):
            if candidate in self._eligible:
                self._waitlist.pop(index)
                self._enrolled.append(candidate)
                return candidate
        return None
