using exam_system.Common.Enums;
using exam_system.Features.Attempts.GetAttemptResults.Dtos;
using exam_system.Features.Attempts.GetAttemptResults.Queries;
using exam_system.Features.Attempts.GetOldAttempt.Queries;
using exam_system.Features.Identity.Shared.Queries;
using exam_system.Features.Shared;
using MediatR;

namespace exam_system.Features.Attempts.GetAttemptResults.Orchestrators;

// EXAM-23: Enforces ownership and blocks mid-attempt result access (Status must be Submitted or TimedOut).
public record GetAttemptResultsOrchestrator(Guid AttemptId, Guid UserId)
    : IRequest<RequestResponse<AttemptResultsDto>>;

public class GetAttemptResultsOrchestratorHandler
    : IRequestHandler<GetAttemptResultsOrchestrator, RequestResponse<AttemptResultsDto>>
{
    private readonly IMediator _mediator;

    public GetAttemptResultsOrchestratorHandler(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<RequestResponse<AttemptResultsDto>> Handle(
        GetAttemptResultsOrchestrator request,
        CancellationToken cancellationToken)
    {
        var studentId = await _mediator.Send(new GetStudentIdByUserIdQuery(request.UserId), cancellationToken);
        if (!studentId.HasValue)
        {
            return RequestResponse<AttemptResultsDto>.Fail("Student profile not found.", 403);
        }

        var attemptCheck = await _mediator.Send(new GetOldQuizAttemptQuery(request.AttemptId), cancellationToken);
        if (!attemptCheck.Success || attemptCheck.Data is null)
        {
            return RequestResponse<AttemptResultsDto>.Fail("Attempt not found.", 404);
        }

        if (attemptCheck.Data.StudentId != studentId.Value)
        {
            return RequestResponse<AttemptResultsDto>.Fail("You are not authorized to view these results.", 403);
        }

        // EXAM-23 AC: Results and correct answers are NEVER exposed mid-attempt.
        if (attemptCheck.Data.Status == AttemptStatus.InProgress)
        {
            return RequestResponse<AttemptResultsDto>.Fail(
                "Attempt is still in progress. Results are only available after submission.",
                409);
        }

        var results = await _mediator.Send(new GetAttemptResultsQuery(request.AttemptId), cancellationToken);
        if (results is null)
        {
            return RequestResponse<AttemptResultsDto>.Fail("Attempt results not found.", 404);
        }

        return RequestResponse<AttemptResultsDto>.Ok(results, "Attempt results retrieved successfully.");
    }
}
