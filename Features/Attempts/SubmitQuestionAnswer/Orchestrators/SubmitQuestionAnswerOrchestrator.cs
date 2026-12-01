using exam_system.Common.Enums;
using exam_system.Features.Attempts.GetOldAttempt.Queries;
using exam_system.Features.Attempts.SubmitAttempt.Orchestrators;
using exam_system.Features.Attempts.SubmitQuestionAnswer.Commands;
using exam_system.Features.Attempts.SubmitQuestionAnswer.Dtos;
using exam_system.Features.Attempts.SubmitQuestionAnswer.Queries;
using exam_system.Features.Identity.Shared.Queries;
using exam_system.Features.Shared;
using MediatR;

namespace exam_system.Features.Attempts.SubmitQuestionAnswer.Orchestrators;

// EXAM-20: Enforces server-side deadline first (auto-submit + 410), then validates question/option and UPSERTs.
public record SubmitQuestionAnswerCommand(
    Guid AttemptId,
    Guid UserId,
    Guid QuestionId,
    Guid? SelectedOptionId
) : IRequest<RequestResponse<AnswerSavedDto>>;

public class SubmitQuestionAnswerOrchestrator
    : IRequestHandler<SubmitQuestionAnswerCommand, RequestResponse<AnswerSavedDto>>
{
    private readonly IMediator _mediator;

    public SubmitQuestionAnswerOrchestrator(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<RequestResponse<AnswerSavedDto>> Handle(
        SubmitQuestionAnswerCommand request,
        CancellationToken cancellationToken)
    {
        var studentId = await _mediator.Send(new GetStudentIdByUserIdQuery(request.UserId), cancellationToken);
        if (!studentId.HasValue)
        {
            return RequestResponse<AnswerSavedDto>.Fail("Student profile not found.", 403);
        }

        var attemptResult = await _mediator.Send(new GetOldQuizAttemptQuery(request.AttemptId), cancellationToken);
        if (!attemptResult.Success || attemptResult.Data is null)
        {
            return RequestResponse<AnswerSavedDto>.Fail("Attempt not found.", 404);
        }

        var attempt = attemptResult.Data;
        if (attempt.StudentId != studentId.Value)
        {
            return RequestResponse<AnswerSavedDto>.Fail("You are not authorized to answer this attempt.", 403);
        }

        if (attempt.Status == AttemptStatus.TimedOut)
        {
            return RequestResponse<AnswerSavedDto>.Fail("Attempt deadline has expired.", 410);
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            return RequestResponse<AnswerSavedDto>.Fail("Attempt has already been submitted.", 409);
        }

        // EXAM-132: Server-side deadline check BEFORE persisting any answer.
        if (DateTime.UtcNow > attempt.Deadline)
        {
            await _mediator.Send(
                new FinalizeAttemptCommand(request.AttemptId, AttemptStatus.TimedOut),
                cancellationToken);

            return RequestResponse<AnswerSavedDto>.Fail(
                "Attempt deadline has expired. Your attempt has been auto-submitted.",
                410);
        }

        var validation = await _mediator.Send(
            new ValidateQuestionOptionForQuizQuery(attempt.QuizId, request.QuestionId, request.SelectedOptionId),
            cancellationToken);

        if (!validation.QuestionBelongsToQuiz)
        {
            return RequestResponse<AnswerSavedDto>.Fail("Question does not belong to this quiz.", 400);
        }

        if (!validation.OptionBelongsToQuestion)
        {
            return RequestResponse<AnswerSavedDto>.Fail("Selected option does not belong to this question.", 400);
        }

        return await _mediator.Send(
            new UpsertStudentQuestionAnswerCommand(request.AttemptId, request.QuestionId, request.SelectedOptionId),
            cancellationToken);
    }
}
