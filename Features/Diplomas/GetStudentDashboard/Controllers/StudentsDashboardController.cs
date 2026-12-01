using exam_system.Common.Enums;
using exam_system.Common.Extensions;
using exam_system.Features.Diplomas.GetStudentDashboard.Orchestrators;
using exam_system.Features.Shared;
using exam_system.ViewModels.Students;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace exam_system.Features.Diplomas.GetStudentDashboard.Controllers;

// EXAM-11: Student Dashboard strictly scoped to the authenticated student via JWT claims.
[ApiController]
[Route("api/students/me/dashboard")]
[Authorize(Roles = nameof(UserRole.Student))]
public class StudentsDashboardController : ControllerBase
{
    private readonly IMediator _mediator;

    public StudentsDashboardController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<EndpointResponse<StudentsDashboardViewModel>>> GetDashboard(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (!userId.HasValue)
            return Unauthorized();

        var result = await _mediator.Send(new StudentsDashBoardOrchestrator(userId.Value), cancellationToken);

        if (!result.Success || result.Data is null)
        {
            return StatusCode(
                result.StatusCode,
                EndpointResponse<StudentsDashboardViewModel>.FromResult(
                    RequestResponse<StudentsDashboardViewModel>.Fail(result.Message, result.StatusCode, result.Errors)));
        }

        var viewModel = new StudentsDashboardViewModel
        {
            AverageScore = result.Data.AverageScore,
            PassRate = result.Data.PassRate,
            TotalTimeSpentMinutes = result.Data.TotalTimeSpentMinutes,
            TotalCompletedAttempts = result.Data.TotalCompletedAttempts,
            EnrolledDiplomas = result.Data.EnrolledDiplomas.Select(d => new StudentDashboardDiplomaViewModel
            {
                DiplomaId = d.DiplomaId,
                Title = d.Title,
                Description = d.Description,
                EnrolledAt = d.EnrolledAt,
                TotalQuizzes = d.TotalQuizzes,
                CompletedQuizzes = d.CompletedQuizzes
            }).ToList(),
            RecentAttempts = result.Data.RecentAttempts.Select(a => new StudentDashboardRecentAttemptViewModel
            {
                AttemptId = a.AttemptId,
                QuizId = a.QuizId,
                QuizTitle = a.QuizTitle,
                DiplomaTitle = a.DiplomaTitle,
                Status = a.Status,
                Score = a.Score,
                Passed = a.Passed,
                StartedAt = a.StartedAt,
                SubmittedAt = a.SubmittedAt
            }).ToList()
        };

        return StatusCode(
            result.StatusCode,
            EndpointResponse<StudentsDashboardViewModel>.FromResult(
                RequestResponse<StudentsDashboardViewModel>.Ok(viewModel, result.Message)));
    }
}
