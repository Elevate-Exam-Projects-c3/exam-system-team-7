using exam_system.Common.Enums;
using exam_system.Features.Attempts.GetOldAttempt.Queries;
using exam_system.Features.Attempts.SubmitAttempt.Dtos;
using exam_system.Features.Identity.Shared.Queries;
using exam_system.Features.Shared;
using MediatR;

namespace exam_system.Features.Attempts.SubmitAttempt.Orchestrators;

// EXAM-22: Explicit student submission flow; routes expired submissions to TimedOut.
public record SubmitAttemptCommand(Guid AttemptId, Guid UserId)
    : IRequest<RequestResponse<SubmitAttemptResultDto>>;

public class SubmitAttemptOrchestrator
    : IRequestHandler<SubmitAttemptCommand, RequestResponse<SubmitAttemptResultDto>>
{
    private readonly IMediator _mediator;

    public SubmitAttemptOrchestrator(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<RequestResponse<SubmitAttemptResultDto>> Handle(
        SubmitAttemptCommand request,
        CancellationToken cancellationToken)
    {
        var studentId = await _mediator.Send(new GetStudentIdByUserIdQuery(request.UserId), cancellationToken);
        if (!studentId.HasValue)
        {
            return RequestResponse<SubmitAttemptResultDto>.Fail("Student profile not found.", 403);
        }

        var attemptResult = await _mediator.Send(new GetOldQuizAttemptQuery(request.AttemptId), cancellationToken);
        if (!attemptResult.Success || attemptResult.Data is null)
        {
            return RequestResponse<SubmitAttemptResultDto>.Fail("Attempt not found.", 404);
        }

        var attempt = attemptResult.Data;
        if (attempt.StudentId != studentId.Value)
        {
            return RequestResponse<SubmitAttemptResultDto>.Fail("You are not authorized to submit this attempt.", 403);
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            return RequestResponse<SubmitAttemptResultDto>.Fail(
                "Attempt has already been submitted or timed out.",
                409);
        }

        var finalStatus = DateTime.UtcNow > attempt.Deadline
            ? AttemptStatus.TimedOut
            : AttemptStatus.Submitted;

        return await _mediator.Send(
            new FinalizeAttemptCommand(request.AttemptId, finalStatus),
            cancellationToken);
    }
}
