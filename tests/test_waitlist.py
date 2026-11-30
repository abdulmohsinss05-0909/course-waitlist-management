import unittest
from waitlist import CourseWaitlist


class CourseWaitlistTests(unittest.TestCase):
    def test_enroll_when_capacity_available(self):
        service = CourseWaitlist(2, {"a", "b"})
        self.assertEqual(service.enroll("a").code, "ENROLLED")
        self.assertEqual(service.available_seats, 1)

    def test_full_course_adds_eligible_learner_to_waitlist(self):
        service = CourseWaitlist(1, {"a", "b"})
        service.enroll("a")
        self.assertEqual(service.enroll("b").code, "WAITLISTED")
        self.assertEqual(service.waitlist, ("b",))

    def test_duplicate_enrollment_does_not_duplicate_records(self):
        service = CourseWaitlist(1, {"a", "b"})
        service.enroll("a")
        service.enroll("a")
        service.enroll("b")
        service.enroll("b")
        self.assertEqual(service.enrolled, ("a",))
        self.assertEqual(service.waitlist, ("b",))

    def test_fifo_promotion(self):
        service = CourseWaitlist(1, {"a", "b", "c"})
        service.enroll("a")
        service.enroll("b")
        service.enroll("c")
        result = service.drop("a")
        self.assertEqual(result.code, "DROPPED_AND_PROMOTED")
        self.assertEqual(service.enrolled, ("b",))
        self.assertEqual(service.waitlist, ("c",))

    def test_prerequisite_failure_prevents_enrollment_and_waitlisting(self):
        service = CourseWaitlist(0, {"eligible"})
        self.assertEqual(service.enroll("ineligible").code, "PREREQUISITE_FAILED")
        self.assertEqual(service.enrolled, ())
        self.assertEqual(service.waitlist, ())

    def test_ineligible_at_front_is_retained_and_next_eligible_promoted(self):
        service = CourseWaitlist(1, {"a", "b", "c"})
        service.enroll("a")
        service.enroll("b")
        service.enroll("c")
        service.set_eligibility("b", False)
        service.drop("a")
        self.assertEqual(service.enrolled, ("c",))
        self.assertEqual(service.waitlist, ("b",))

    def test_invalid_and_repeated_drops_are_safe(self):
        service = CourseWaitlist(1, {"a"})
        self.assertEqual(service.drop("").code, "INVALID_LEARNER")
        service.enroll("a")
        self.assertEqual(service.drop("a").code, "DROPPED")
        self.assertEqual(service.drop("a").code, "NOT_ENROLLED")
        self.assertEqual(service.available_seats, 1)

    def test_invalid_capacity_rejected(self):
        with self.assertRaises(ValueError):
            CourseWaitlist(-1)


if __name__ == "__main__":
    unittest.main()
