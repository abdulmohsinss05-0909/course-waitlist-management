using CourseWaitlist.Api.Services;
using Xunit;

namespace CourseWaitlist.Tests;

public sealed class CourseWaitlistServiceTests
{
    [Fact]
    public void EnrollsLearnerWhenSeatIsAvailable()
    {
        var service = new CourseWaitlistService(1);
        var result = service.Enroll("learner-1", true);
        Assert.Equal(EnrollmentOutcome.Enrolled, result.Outcome);
        Assert.Equal(new[] { "learner-1" }, service.GetStatus().EnrolledLearners);
        Assert.Equal(0, service.GetStatus().AvailableSeats);
    }

    [Fact]
    public void AddsEligibleLearnerToWaitlistWhenCourseIsFull()
    {
        var service = new CourseWaitlistService(1);
        service.Enroll("learner-1", true);
        var result = service.Enroll("learner-2", true);
        Assert.Equal(EnrollmentOutcome.Waitlisted, result.Outcome);
        Assert.Equal(new[] { "learner-2" }, service.GetStatus().WaitlistedLearners);
    }

    [Fact]
    public void RejectsLearnerWhoDoesNotMeetPrerequisites()
    {
        var service = new CourseWaitlistService(2);
        var result = service.Enroll("learner-1", false);
        Assert.Equal(EnrollmentOutcome.RejectedPrerequisite, result.Outcome);
        Assert.Empty(service.GetStatus().EnrolledLearners);
        Assert.Empty(service.GetStatus().WaitlistedLearners);
    }

    [Fact]
    public void PreventsDuplicateEnrollmentAndWaitlistRequestsCaseInsensitively()
    {
        var service = new CourseWaitlistService(1);
        service.Enroll("learner-1", true);
        service.Enroll("learner-2", true);
        Assert.Equal(EnrollmentOutcome.Duplicate, service.Enroll("LEARNER-1", true).Outcome);
        Assert.Equal(EnrollmentOutcome.Duplicate, service.Enroll("Learner-2", true).Outcome);
        Assert.Single(service.GetStatus().EnrolledLearners);
        Assert.Single(service.GetStatus().WaitlistedLearners);
    }

    [Fact]
    public void PromotesEarliestEligibleWaitlistedLearnerAfterDrop()
    {
        var service = new CourseWaitlistService(1);
        service.Enroll("learner-1", true);
        service.Enroll("learner-2", true);
        service.Enroll("learner-3", true);
        service.Drop("learner-1");
        var status = service.GetStatus();
        Assert.Equal(new[] { "learner-2" }, status.EnrolledLearners);
        Assert.Equal(new[] { "learner-3" }, status.WaitlistedLearners);
    }

    [Fact]
    public void SkipsButRetainsWaitlistedLearnerWhoBecomesIneligible()
    {
        var service = new CourseWaitlistService(1);
        service.Enroll("learner-1", true);
        service.Enroll("learner-2", true);
        service.Enroll("learner-3", true);
        service.UpdatePrerequisiteStatus("learner-2", false);

        service.Drop("learner-1");
        var status = service.GetStatus();
        Assert.Equal(new[] { "learner-3" }, status.EnrolledLearners);
        Assert.Equal(new[] { "learner-2" }, status.WaitlistedLearners);
    }

    [Fact]
    public void InvalidOrRepeatedDropDoesNotChangeState()
    {
        var service = new CourseWaitlistService(1);
        service.Enroll("learner-1", true);
        var before = service.GetStatus();
        Assert.Equal(EnrollmentOutcome.InvalidRequest, service.Drop(" ").Outcome);
        Assert.Equal(EnrollmentOutcome.NotEnrolled, service.Drop("learner-2").Outcome);
        service.Drop("learner-1");
        Assert.Equal(EnrollmentOutcome.NotEnrolled, service.Drop("learner-1").Outcome);
        Assert.Empty(service.GetStatus().EnrolledLearners);
        Assert.Equal(before.Capacity, service.GetStatus().Capacity);
    }

    [Fact]
    public void RejectsNegativeCapacity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CourseWaitlistService(-1));
    }

    [Fact]
    public async Task ConcurrentEnrollmentsNeverExceedCapacity()
    {
        const int capacity = 10;
        const int requests = 100;
        var service = new CourseWaitlistService(capacity);
        var tasks = Enumerable.Range(0, requests)
            .Select(i => Task.Run(() => service.Enroll($"learner-{i}", true)));
        await Task.WhenAll(tasks);
        var status = service.GetStatus();
        Assert.Equal(capacity, status.EnrolledLearners.Count);
        Assert.Equal(requests - capacity, status.WaitlistedLearners.Count);
        Assert.Equal(requests, status.EnrolledLearners.Concat(status.WaitlistedLearners).Distinct().Count());
        Assert.Equal(0, status.AvailableSeats);
    }
}
