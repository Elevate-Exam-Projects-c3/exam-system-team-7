using exam_system.Common.Enums;
using exam_system.Dtos.Attempts;
using exam_system.Features.Attempts.CheckRemainingTime.Orchestrators;
using exam_system.Features.Attempts.GetOldAttempt.Queries;
using exam_system.Features.Attempts.SubmitAttempt.Orchestrators;
using exam_system.Features.Identity.Shared.Queries;
using exam_system.Features.Shared;
using MediatR;

namespace exam_system.Features.Attempts.CheckRemainingTime.Handlers
{
    public class GetAttemptTimeRemainingOrchestratorHandler
        : IRequestHandler<GetAttemptTimeRemainingOrchestrator, RequestResponse<AttemptTimeRemainingDto>>
    {
        private readonly IMediator _mediator;

        public GetAttemptTimeRemainingOrchestratorHandler(IMediator mediator)
        {
            _mediator = mediator;
        }

        public async Task<RequestResponse<AttemptTimeRemainingDto>> Handle(
            GetAttemptTimeRemainingOrchestrator request,
            CancellationToken cancellationToken)
        {
            var studentId = await _mediator.Send(new GetStudentIdByUserIdQuery(request.UserId), cancellationToken);
            if (!studentId.HasValue)
            {
                return RequestResponse<AttemptTimeRemainingDto>.Fail("Student profile not found.", 403);
            }

            var attemptResult = await _mediator.Send(new GetOldQuizAttemptQuery(request.attemptId), cancellationToken);
            if (!attemptResult.Success || attemptResult.Data == null)
            {
                return RequestResponse<AttemptTimeRemainingDto>.Fail(attemptResult.Message, attemptResult.StatusCode, attemptResult.Errors);
            }

            var attempt = attemptResult.Data;
            if (attempt.StudentId != studentId.Value)
            {
                return RequestResponse<AttemptTimeRemainingDto>.Fail("You are not authorized to access this attempt.", 403);
            }

            var timeNow = DateTime.UtcNow;

            // Already submitted or timed out: remaining time is 0.
            if (attempt.Status != AttemptStatus.InProgress)
            {
                return RequestResponse<AttemptTimeRemainingDto>.Ok(
                    new AttemptTimeRemainingDto
                    {
                        AttemptId = request.attemptId,
                        ServerTimeUtc = timeNow,
                        Deadline = attempt.Deadline,
                        RemainingSeconds = 0,
                        Status = attempt.Status
                    },
                    attempt.Status == AttemptStatus.TimedOut
                        ? "Attempt has timed out."
                        : "Attempt has already been submitted.");
            }

            // EXAM-21 & EXAM-135: If deadline expired while InProgress, trigger auto-submit + scoring immediately.
            if (timeNow > attempt.Deadline)
            {
                await _mediator.Send(new FinalizeAttemptCommand(request.attemptId, AttemptStatus.TimedOut), cancellationToken);

                return RequestResponse<AttemptTimeRemainingDto>.Ok(
                    new AttemptTimeRemainingDto
                    {
                        AttemptId = request.attemptId,
                        ServerTimeUtc = timeNow,
                        Deadline = attempt.Deadline,
                        RemainingSeconds = 0,
                        Status = AttemptStatus.TimedOut
                    },
                    "Attempt deadline has expired and was auto-submitted.");
            }

            var remainingSeconds = (long)Math.Ceiling((attempt.Deadline - timeNow).TotalSeconds);

            return RequestResponse<AttemptTimeRemainingDto>.Ok(
                new AttemptTimeRemainingDto
                {
                    AttemptId = request.attemptId,
                    ServerTimeUtc = timeNow,
                    Deadline = attempt.Deadline,
                    RemainingSeconds = Math.Max(0, remainingSeconds),
                    Status = attempt.Status
                },
                "Remaining time retrieved successfully.");
        }
    }
}
