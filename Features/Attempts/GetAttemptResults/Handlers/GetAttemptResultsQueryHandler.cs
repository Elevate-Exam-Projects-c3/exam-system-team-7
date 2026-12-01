using exam_system.Domain.Entities.Attempts;
using exam_system.Features.Attempts.GetAttemptResults.Dtos;
using exam_system.Features.Attempts.GetAttemptResults.Queries;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Features.Attempts.GetAttemptResults.Handlers;

public class GetAttemptResultsQueryHandler
    : IRequestHandler<GetAttemptResultsQuery, AttemptResultsDto?>
{
    private readonly IGenericRepository<QuizAttempt> _attempts;

    public GetAttemptResultsQueryHandler(IGenericRepository<QuizAttempt> attempts)
    {
        _attempts = attempts;
    }

    public async Task<AttemptResultsDto?> Handle(
        GetAttemptResultsQuery request,
        CancellationToken cancellationToken)
    {
        return await _attempts
            .Get(a => a.Id == request.AttemptId && !a.IsDeleted)
            .AsNoTracking()
            .Select(a => new AttemptResultsDto
            {
                AttemptId = a.Id,
                QuizId = a.QuizId,
                QuizTitle = a.Quiz.Title,
                Status = a.Status.ToString(),
                Score = a.Score ?? 0.0,
                PassScore = a.Quiz.PassScore ?? 60,
                Passed = a.Passed ?? false,
                StartedAt = a.StartTime,
                SubmittedAt = a.SubmittedAt,
                Questions = a.Quiz.Questions
                    .Where(q => !q.IsDeleted)
                    .OrderBy(q => q.OrderIndex)
                    .Select(q => new QuestionResultItemDto
                    {
                        QuestionId = q.Id,
                        QuestionText = q.Text,
                        Explanation = q.Explanation,
                        SelectedOptionId = a.Answers
                            .Where(ans => !ans.IsDeleted && ans.QuestionId == q.Id)
                            .Select(ans => ans.SelectedOptionId)
                            .FirstOrDefault(),
                        SelectedOptionText = a.Answers
                            .Where(ans => !ans.IsDeleted && ans.QuestionId == q.Id && ans.SelectedOption != null)
                            .Select(ans => ans.SelectedOption!.OptionText)
                            .FirstOrDefault(),
                        IsCorrect = a.Answers
                            .Where(ans => !ans.IsDeleted && ans.QuestionId == q.Id)
                            .Select(ans => ans.SelectedOptionId != null && ans.SelectedOption != null && ans.SelectedOption.IsCorrect)
                            .FirstOrDefault(),
                        CorrectOptionId = q.Options
                            .Where(o => !o.IsDeleted && o.IsCorrect)
                            .Select(o => (Guid?)o.Id)
                            .FirstOrDefault(),
                        CorrectOptionText = q.Options
                            .Where(o => !o.IsDeleted && o.IsCorrect)
                            .Select(o => o.OptionText)
                            .FirstOrDefault()
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
    }
}
