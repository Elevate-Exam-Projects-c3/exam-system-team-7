using exam_system.Domain.Entities.Attempts;
using exam_system.Features.Attempts.SubmitAttempt.Dtos;
using exam_system.Features.Attempts.SubmitAttempt.Queries;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Features.Attempts.SubmitAttempt.Handlers;

public class GetAttemptScoringDataQueryHandler
    : IRequestHandler<GetAttemptScoringDataQuery, AttemptScoringDataDto?>
{
    private readonly IGenericRepository<QuizAttempt> _attempts;

    public GetAttemptScoringDataQueryHandler(IGenericRepository<QuizAttempt> attempts)
    {
        _attempts = attempts;
    }

    public async Task<AttemptScoringDataDto?> Handle(
        GetAttemptScoringDataQuery request,
        CancellationToken cancellationToken)
    {
        return await _attempts
            .Get(a => a.Id == request.AttemptId && !a.IsDeleted)
            .AsNoTracking()
            .Select(a => new AttemptScoringDataDto
            {
                AttemptId = a.Id,
                QuizId = a.QuizId,
                PassScore = a.Quiz.PassScore ?? 60,
                TotalQuestions = a.Quiz.Questions.Count(q => !q.IsDeleted),
                Answers = a.Answers
                    .Where(ans => !ans.IsDeleted)
                    .Select(ans => new AnswerEvaluationItemDto(
                        ans.Id,
                        ans.SelectedOptionId != null && ans.SelectedOption != null && ans.SelectedOption.IsCorrect))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
    }
}
