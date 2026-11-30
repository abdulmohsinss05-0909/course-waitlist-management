using CourseWaitlist.Api.Models;
using CourseWaitlist.Api.Services;

var builder = WebApplication.CreateBuilder(args);
var capacity = builder.Configuration.GetValue<int?>("Course:Capacity") ?? 2;
builder.Services.AddSingleton(new CourseWaitlistService(capacity));

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    name = "Course Waitlist API",
    endpoints = new[] { "GET /api/course", "POST /api/course/enroll", "DELETE /api/course/enroll/{learnerId}", "PUT /api/course/learners/{learnerId}/prerequisites" }
}));

app.MapGet("/api/course", (CourseWaitlistService service) =>
{
    var status = service.GetStatus();
    return Results.Ok(new CourseStatusResponse(status.Capacity, status.EnrolledLearners,
        status.WaitlistedLearners, status.AvailableSeats));
});

app.MapPost("/api/course/enroll", (EnrollmentRequest request, CourseWaitlistService service) =>
{
    var result = service.Enroll(request.LearnerId, request.PrerequisitesSatisfied);
    return result.Outcome switch
    {
        EnrollmentOutcome.Enrolled => Results.Ok(new OperationResponse(true, result.Message, result.LearnerId)),
        EnrollmentOutcome.Waitlisted => Results.Accepted("/api/course", new OperationResponse(true, result.Message, result.LearnerId)),
        EnrollmentOutcome.InvalidRequest => Results.BadRequest(new OperationResponse(false, result.Message)),
        EnrollmentOutcome.Duplicate => Results.Conflict(new OperationResponse(false, result.Message, result.LearnerId)),
        EnrollmentOutcome.RejectedPrerequisite => Results.UnprocessableEntity(new OperationResponse(false, result.Message, result.LearnerId)),
        _ => Results.BadRequest(new OperationResponse(false, result.Message, result.LearnerId))
    };
});

app.MapDelete("/api/course/enroll/{learnerId}", (string learnerId, CourseWaitlistService service) =>
{
    var result = service.Drop(learnerId);
    return result.Outcome switch
    {
        EnrollmentOutcome.Dropped => Results.Ok(new OperationResponse(true, result.Message, result.LearnerId)),
        EnrollmentOutcome.InvalidRequest => Results.BadRequest(new OperationResponse(false, result.Message)),
        _ => Results.NotFound(new OperationResponse(false, result.Message, result.LearnerId))
    };
});

app.MapPut("/api/course/learners/{learnerId}/prerequisites", (string learnerId,
    PrerequisiteUpdateRequest request, CourseWaitlistService service) =>
{
    var result = service.UpdatePrerequisiteStatus(learnerId, request.PrerequisitesSatisfied);
    return result.Success
        ? Results.Ok(new OperationResponse(true, result.Message, result.LearnerId))
        : Results.NotFound(new OperationResponse(false, result.Message, result.LearnerId));
});

app.Run();

public partial class Program { }
