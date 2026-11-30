namespace CourseWaitlist.Api.Services;

public enum EnrollmentOutcome
{
    Enrolled,
    Waitlisted,
    RejectedPrerequisite,
    Duplicate,
    InvalidRequest,
    NotEnrolled,
    Dropped,
    Updated
}

public sealed record EnrollmentResult(EnrollmentOutcome Outcome, string Message, string? LearnerId = null)
{
    public bool Success => Outcome is EnrollmentOutcome.Enrolled or EnrollmentOutcome.Waitlisted or EnrollmentOutcome.Updated;
}

/// <summary>
/// Thread-safe, in-memory enrollment and FIFO waitlist for one course offering.
/// All state transitions are guarded by one lock so capacity cannot be overbooked.
/// </summary>
public sealed class CourseWaitlistService
{
    private sealed record WaitlistEntry(string LearnerId);

    private readonly object _gate = new();
    private readonly int _capacity;
    private readonly List<string> _enrolled = [];
    private readonly List<WaitlistEntry> _waitlist = [];
    private readonly Dictionary<string, bool> _prerequisiteStatus = new(StringComparer.OrdinalIgnoreCase);

    public CourseWaitlistService(int capacity)
    {
        if (capacity < 0)
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity cannot be negative.");

        _capacity = capacity;
    }

    public EnrollmentResult Enroll(string? learnerId, bool prerequisitesSatisfied)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
            return new(EnrollmentOutcome.InvalidRequest, "Learner ID is required.");

        learnerId = learnerId.Trim();
        lock (_gate)
        {
            if (ContainsLearner(learnerId))
                return new(EnrollmentOutcome.Duplicate, "Learner is already enrolled or waitlisted.", learnerId);

            _prerequisiteStatus[learnerId] = prerequisitesSatisfied;
            if (!prerequisitesSatisfied)
                return new(EnrollmentOutcome.RejectedPrerequisite, "Learner does not satisfy the course prerequisites.", learnerId);

            if (_enrolled.Count < _capacity)
            {
                _enrolled.Add(learnerId);
                return new(EnrollmentOutcome.Enrolled, "Enrollment confirmed.", learnerId);
            }

            _waitlist.Add(new WaitlistEntry(learnerId));
            return new(EnrollmentOutcome.Waitlisted, "Course is full. Learner added to the waitlist.", learnerId);
        }
    }

    public EnrollmentResult Drop(string? learnerId)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
            return new(EnrollmentOutcome.InvalidRequest, "Learner ID is required.");

        learnerId = learnerId.Trim();
        lock (_gate)
        {
            var enrolledIndex = _enrolled.FindIndex(x => string.Equals(x, learnerId, StringComparison.OrdinalIgnoreCase));
            if (enrolledIndex < 0)
                return new(EnrollmentOutcome.NotEnrolled, "Learner is not currently enrolled.", learnerId);

            _enrolled.RemoveAt(enrolledIndex);
            PromoteNextEligible();
            return new(EnrollmentOutcome.Dropped, "Enrollment dropped successfully.", learnerId);
        }
    }

    /// <summary>
    /// Updates current prerequisite eligibility. This models prerequisite changes after
    /// a learner has joined the queue and allows promotion to re-check eligibility.
    /// </summary>
    public EnrollmentResult UpdatePrerequisiteStatus(string? learnerId, bool prerequisitesSatisfied)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
            return new(EnrollmentOutcome.InvalidRequest, "Learner ID is required.");

        learnerId = learnerId.Trim();
        lock (_gate)
        {
            if (!ContainsLearner(learnerId))
                return new(EnrollmentOutcome.NotEnrolled, "Learner is not enrolled or waitlisted.", learnerId);

            _prerequisiteStatus[learnerId] = prerequisitesSatisfied;
            return new(EnrollmentOutcome.Updated, "Prerequisite status updated.", learnerId);
        }
    }

    public CourseStatus GetStatus()
    {
        lock (_gate)
        {
            return new CourseStatus(
                _capacity,
                _enrolled.ToArray(),
                _waitlist.Select(x => x.LearnerId).ToArray(),
                _capacity - _enrolled.Count);
        }
    }

    private bool ContainsLearner(string learnerId) =>
        _enrolled.Any(x => string.Equals(x, learnerId, StringComparison.OrdinalIgnoreCase)) ||
        _waitlist.Any(x => string.Equals(x.LearnerId, learnerId, StringComparison.OrdinalIgnoreCase));

    private void PromoteNextEligible()
    {
        // Policy: retain an ineligible learner in their original queue position,
        // but skip them and promote the earliest currently eligible learner.
        for (var index = 0; index < _waitlist.Count; index++)
        {
            var candidate = _waitlist[index];
            if (!_prerequisiteStatus.TryGetValue(candidate.LearnerId, out var eligible) || !eligible)
                continue;

            _waitlist.RemoveAt(index);
            _enrolled.Add(candidate.LearnerId);
            return;
        }
    }
}

public sealed record CourseStatus(
    int Capacity,
    IReadOnlyList<string> EnrolledLearners,
    IReadOnlyList<string> WaitlistedLearners,
    int AvailableSeats);
