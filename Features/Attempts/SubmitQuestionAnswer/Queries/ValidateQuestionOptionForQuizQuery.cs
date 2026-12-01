using exam_system.Features.Attempts.SubmitQuestionAnswer.Dtos;
using MediatR;

namespace exam_system.Features.Attempts.SubmitQuestionAnswer.Queries;

// Read-only check verifying the question belongs to the quiz and (if non-null) the option belongs to that question.
public record ValidateQuestionOptionForQuizQuery(
    Guid QuizId,
    Guid QuestionId,
    Guid? SelectedOptionId
) : IRequest<QuestionOptionValidationDto>;
