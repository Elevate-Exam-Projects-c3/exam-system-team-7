using exam_system.Dtos;
using exam_system.Features.Diplomas.GetStudentDashboard.Queries;
using exam_system.Features.Identity.Shared.Queries;
using exam_system.Features.Shared;
using MediatR;

namespace exam_system.Features.Diplomas.GetStudentDashboard.Orchestrators;

public class StudentDashBoardOrchestratorHandler
    : IRequestHandler<StudentsDashBoardOrchestrator, RequestResponse<StudentsDashboardDto>>
{
    private readonly IMediator _mediator;

    public StudentDashBoardOrchestratorHandler(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<RequestResponse<StudentsDashboardDto>> Handle(
        StudentsDashBoardOrchestrator request,
        CancellationToken cancellationToken)
    {
        var studentId = await _mediator.Send(new GetStudentIdByUserIdQuery(request.UserId), cancellationToken);
        if (!studentId.HasValue)
        {
            return RequestResponse<StudentsDashboardDto>.Fail("Student profile not found.", 403);
        }

        var stats = await _mediator.Send(new GetStudentAggregateStatsQuery(studentId.Value), cancellationToken);
        var enrolledDiplomas = await _mediator.Send(new GetStudentEnrolledDiplomasQuery(studentId.Value), cancellationToken);
        var recentAttempts = await _mediator.Send(new GetStudentRecentAttemptsQuery(studentId.Value), cancellationToken);

        var dto = new StudentsDashboardDto
        {
            AverageScore = stats.AverageScore,
            PassRate = stats.PassRate,
            TotalTimeSpentMinutes = stats.TotalTimeSpentMinutes,
            TotalCompletedAttempts = stats.TotalCompletedAttempts,
            EnrolledDiplomas = enrolledDiplomas,
            RecentAttempts = recentAttempts
        };

        return RequestResponse<StudentsDashboardDto>.Ok(dto, "Student dashboard retrieved successfully.");
    }
}
