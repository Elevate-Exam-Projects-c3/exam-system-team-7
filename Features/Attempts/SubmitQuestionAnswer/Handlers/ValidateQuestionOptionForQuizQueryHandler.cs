using exam_system.Domain.Entities.Quizzes;
using exam_system.Features.Attempts.SubmitQuestionAnswer.Dtos;
using exam_system.Features.Attempts.SubmitQuestionAnswer.Queries;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Features.Attempts.SubmitQuestionAnswer.Handlers;

public class ValidateQuestionOptionForQuizQueryHandler
    : IRequestHandler<ValidateQuestionOptionForQuizQuery, QuestionOptionValidationDto>
{
    private readonly IGenericRepository<Question> _questions;

    public ValidateQuestionOptionForQuizQueryHandler(IGenericRepository<Question> questions)
    {
        _questions = questions;
    }

    public async Task<QuestionOptionValidationDto> Handle(
        ValidateQuestionOptionForQuizQuery request,
        CancellationToken cancellationToken)
    {
        var check = await _questions
            .Get(q => q.Id == request.QuestionId && q.QuizId == request.QuizId && !q.IsDeleted)
            .AsNoTracking()
            .Select(q => new
            {
                OptionValid = !request.SelectedOptionId.HasValue ||
                              q.Options.Any(o => o.Id == request.SelectedOptionId.Value && !o.IsDeleted)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (check is null)
        {
            return new QuestionOptionValidationDto(QuestionBelongsToQuiz: false, OptionBelongsToQuestion: false);
        }

        return new QuestionOptionValidationDto(QuestionBelongsToQuiz: true, OptionBelongsToQuestion: check.OptionValid);
    }
}
