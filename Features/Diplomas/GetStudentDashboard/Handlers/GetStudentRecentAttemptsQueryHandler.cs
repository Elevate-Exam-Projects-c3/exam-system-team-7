using exam_system.Domain.Entities.Attempts;
using exam_system.Dtos;
using exam_system.Features.Diplomas.GetStudentDashboard.Queries;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Features.Diplomas.GetStudentDashboard.Handlers;

public class GetStudentRecentAttemptsQueryHandler
    : IRequestHandler<GetStudentRecentAttemptsQuery, List<StudentDashboardRecentAttemptDto>>
{
    private readonly IGenericRepository<QuizAttempt> _attempts;

    public GetStudentRecentAttemptsQueryHandler(IGenericRepository<QuizAttempt> attempts)
    {
        _attempts = attempts;
    }

    public async Task<List<StudentDashboardRecentAttemptDto>> Handle(
        GetStudentRecentAttemptsQuery request,
        CancellationToken cancellationToken)
    {
        return await _attempts
            .Get(a => !a.IsDeleted && a.StudentId == request.StudentId)
            .AsNoTracking()
            .OrderByDescending(a => a.SubmittedAt ?? a.StartTime)
            .Take(request.Limit)
            .Select(a => new StudentDashboardRecentAttemptDto
            {
                AttemptId = a.Id,
                QuizId = a.QuizId,
                QuizTitle = a.Quiz.Title,
                DiplomaTitle = a.Quiz.Diploma.Title,
                Status = a.Status.ToString(),
                Score = a.Score,
                Passed = a.Passed,
                StartedAt = a.StartTime,
                SubmittedAt = a.SubmittedAt
            })
            .ToListAsync(cancellationToken);
    }
}
