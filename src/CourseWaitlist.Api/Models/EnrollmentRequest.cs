namespace CourseWaitlist.Api.Models;

public sealed record EnrollmentRequest(string LearnerId, bool PrerequisitesSatisfied);
public sealed record PrerequisiteUpdateRequest(bool PrerequisitesSatisfied);
public sealed record OperationResponse(bool Success, string Message, string? LearnerId = null);
public sealed record CourseStatusResponse(
    int Capacity,
    IReadOnlyList<string> EnrolledLearners,
    IReadOnlyList<string> WaitlistedLearners,
    int AvailableSeats);
