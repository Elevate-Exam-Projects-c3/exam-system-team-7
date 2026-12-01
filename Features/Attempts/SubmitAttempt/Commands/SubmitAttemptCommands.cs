using exam_system.Common.Enums;
using exam_system.Features.Attempts.SubmitAttempt.Dtos;
using exam_system.Features.Shared;
using MediatR;

namespace exam_system.Features.Attempts.SubmitAttempt.Commands;

// Single-entity write: stamps IsCorrect on each StudentQuestionAnswer row of the attempt.
public record UpdateAnswersCorrectnessCommand(
    Guid AttemptId,
    IReadOnlyList<AnswerEvaluationItemDto> Evaluations
) : IRequest<RequestResponse<bool>>;

// Single-entity write: transitions QuizAttempt to Submitted/TimedOut with Score, Passed, and SubmittedAt.
public record CompleteQuizAttemptCommand(
    Guid AttemptId,
    AttemptStatus Status,
    double Score,
    bool Passed,
    DateTime SubmittedAt
) : IRequest<RequestResponse<bool>>;
