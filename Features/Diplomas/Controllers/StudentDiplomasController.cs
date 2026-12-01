using exam_system.Common.Enums;
using exam_system.Common.Extensions;
using exam_system.Dtos.Diploma.BrowseDiplomas;
using exam_system.Features.Diplomas.BrowseDiplomas.Orchestrators;
using exam_system.Features.Diplomas.EnrollDiploma.Orchestrators;
using exam_system.Features.Diplomas.GetStudentDiplomaDetail.Orchestrators;
using exam_system.Features.Shared;
using exam_system.ViewModels.Diplomas.BrowseDiplomas;
using exam_system.ViewModels.Diplomas.GetStudentDiplomaDetail;
using exam_system.ViewModels.Diplomas.Mappers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace exam_system.Features.Diplomas.Controllers;

// Student-facing Diploma Catalog & Enrollment endpoints under /api/diplomas (EXAM-9, EXAM-10, EXAM-12).
[ApiController]
[Route("api/diplomas")]
[Authorize(Roles = nameof(UserRole.Student))]
public class StudentDiplomasController : ControllerBase
{
    private readonly IMediator _mediator;

    public StudentDiplomasController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // GET /api/diplomas — EXAM-9 Browse Diplomas
    [HttpGet]
    public async Task<IActionResult> Browse([FromQuery] BrowseDiplomasViewModel viewModel, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (!userId.HasValue)
            return Unauthorized();

        var result = await _mediator.Send(
            new BrowseDiplomasOrchestrator(userId.Value, viewModel.ToDto()),
            cancellationToken);

        var response = EndpointResponse<PaginatedResult<BrowseDiplomaItemDto>>.FromResult(result);
        return StatusCode(response.StatusCode, response);
    }

    // GET /api/diplomas/{id} — EXAM-10 View Diploma Detail & Published Quizzes
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetDetail(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (!userId.HasValue)
            return Unauthorized();

        var result = await _mediator.Send(
            new GetStudentDiplomaDetailOrchestrator(id, userId.Value),
            cancellationToken);

        if (!result.Success || result.Data is null)
        {
            return StatusCode(
                result.StatusCode,
                EndpointResponse<StudentDiplomaDetailViewModel>.FromResult(
                    RequestResponse<StudentDiplomaDetailViewModel>.Fail(result.Message, result.StatusCode, result.Errors)));
        }

        var viewModel = new StudentDiplomaDetailViewModel
        {
            Id = result.Data.Id,
            Title = result.Data.Title,
            Description = result.Data.Description,
            IsEnrolled = result.Data.IsEnrolled,
            Quizzes = result.Data.Quizzes.Select(q => new StudentDiplomaQuizViewModel
            {
                Id = q.Id,
                Title = q.Title,
                Instructions = q.Instructions,
                DurationMinutes = q.DurationMinutes,
                PassScore = q.PassScore,
                MaxAttempts = q.MaxAttempts,
                AttemptsUsed = q.AttemptsUsed,
                CanAttempt = q.CanAttempt,
                IsResumable = q.IsResumable,
                InProgressAttemptId = q.InProgressAttemptId
            }).ToList()
        };

        return StatusCode(
            result.StatusCode,
            EndpointResponse<StudentDiplomaDetailViewModel>.FromResult(
                RequestResponse<StudentDiplomaDetailViewModel>.Ok(viewModel, result.Message)));
    }

    // POST /api/diplomas/{id}/enroll — EXAM-12 Enroll in a Diploma
    [HttpPost("{id:guid}/enroll")]
    public async Task<IActionResult> Enroll(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (!userId.HasValue)
            return Unauthorized();

        var result = await _mediator.Send(
            new EnrollDiplomaOrchestrator(id, userId.Value),
            cancellationToken);

        var response = EndpointResponse<bool>.FromResult(result);
        return StatusCode(response.StatusCode, response);
    }
}
