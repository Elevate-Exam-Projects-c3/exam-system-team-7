using exam_system.Features.Attempts.SubmitQuestionAnswer.Orchestrators;
using FluentValidation;

namespace exam_system.Features.Attempts.SubmitQuestionAnswer.Validators;

// Shape validation only (sync, no DB access).
public class SubmitQuestionAnswerCommandValidator : AbstractValidator<SubmitQuestionAnswerCommand>
{
    public SubmitQuestionAnswerCommandValidator()
    {
        RuleFor(x => x.AttemptId)
            .NotEmpty()
            .WithMessage("Attempt Id is required.");

        RuleFor(x => x.QuestionId)
            .NotEmpty()
            .WithMessage("Question Id is required.");
    }
}
