using exam_system.Common.Enums;
using exam_system.Features.Attempts.SubmitAttempt.Commands;
using exam_system.Features.Attempts.SubmitAttempt.Dtos;
using exam_system.Features.Attempts.SubmitAttempt.Queries;
using exam_system.Features.Shared;
using exam_system.Persistence.DataAccess;
using MediatR;

namespace exam_system.Features.Attempts.SubmitAttempt.Orchestrators;

// Shared scoring + finalization flow (EXAM-134 & EXAM-135) invoked by explicit submit,
// late submit, expired answer/time-remaining checks, and the background timeout service.
public record FinalizeAttemptCommand(Guid AttemptId, AttemptStatus FinalStatus)
    : IRequest<RequestResponse<SubmitAttemptResultDto>>;

public class FinalizeAttemptOrchestrator
    : IRequestHandler<FinalizeAttemptCommand, RequestResponse<SubmitAttemptResultDto>>
{
    private readonly IMediator _mediator;
    private readonly IUnitOfWork _unitOfWork;

    public FinalizeAttemptOrchestrator(IMediator mediator, IUnitOfWork unitOfWork)
    {
        _mediator = mediator;
        _unitOfWork = unitOfWork;
    }

    public async Task<RequestResponse<SubmitAttemptResultDto>> Handle(
        FinalizeAttemptCommand request,
        CancellationToken cancellationToken)
    {
        var scoringData = await _mediator.Send(new GetAttemptScoringDataQuery(request.AttemptId), cancellationToken);
        if (scoringData is null)
        {
            return RequestResponse<SubmitAttemptResultDto>.Fail("Attempt not found.", 404);
        }

        int correctCount = scoringData.Answers.Count(a => a.IsCorrect);
        double score = scoringData.TotalQuestions > 0
            ? Math.Round((double)correctCount / scoringData.TotalQuestions * 100.0, 2)
            : 0.0;
        bool passed = score >= scoringData.PassScore;
        var submittedAt = DateTime.UtcNow;

        await _unitOfWork.BeginTransactionAsync();
        var committed = false;
        try
        {
            await _mediator.Send(
                new UpdateAnswersCorrectnessCommand(request.AttemptId, scoringData.Answers),
                cancellationToken);

            var completeResult = await _mediator.Send(
                new CompleteQuizAttemptCommand(
                    request.AttemptId,
                    request.FinalStatus,
                    score,
                    passed,
                    submittedAt),
                cancellationToken);

            if (!completeResult.Success)
            {
                return RequestResponse<SubmitAttemptResultDto>.Fail(completeResult.Message, completeResult.StatusCode);
            }

            await _unitOfWork.CommitTransactionAsync();
            committed = true;

            var dto = new SubmitAttemptResultDto
            {
                AttemptId = request.AttemptId,
                QuizId = scoringData.QuizId,
                Status = request.FinalStatus,
                Score = score,
                PassScore = scoringData.PassScore,
                Passed = passed,
                CorrectAnswers = correctCount,
                TotalQuestions = scoringData.TotalQuestions,
                SubmittedAt = submittedAt
            };

            var message = request.FinalStatus == AttemptStatus.TimedOut
                ? "Attempt deadline expired and was auto-submitted."
                : "Quiz submitted successfully.";

            return RequestResponse<SubmitAttemptResultDto>.Ok(dto, message);
        }
        finally
        {
            if (!committed)
            {
                await _unitOfWork.RollbackTransactionAsync();
            }
        }
    }
}
