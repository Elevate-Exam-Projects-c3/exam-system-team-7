using exam_system.Common.Enums;
using exam_system.Domain.Entities.Attempts;
using exam_system.Dtos;
using exam_system.Features.Diplomas.GetStudentDashboard.Queries;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Features.Diplomas.GetStudentDashboard.Handlers;

public class GetStudentAggregateStatsQueryHandler
    : IRequestHandler<GetStudentAggregateStatsQuery, StudentDashboardStatsDto>
{
    private readonly IGenericRepository<QuizAttempt> _attempts;

    public GetStudentAggregateStatsQueryHandler(IGenericRepository<QuizAttempt> attempts)
    {
        _attempts = attempts;
    }

    public async Task<StudentDashboardStatsDto> Handle(
        GetStudentAggregateStatsQuery request,
        CancellationToken cancellationToken)
    {
        var completed = await _attempts
            .Get(a => !a.IsDeleted
                   && a.StudentId == request.StudentId
                   && (a.Status == AttemptStatus.Submitted || a.Status == AttemptStatus.TimedOut))
            .AsNoTracking()
            .Select(a => new
            {
                a.Score,
                a.Passed,
                a.StartTime,
                a.Deadline,
                a.SubmittedAt
            })
            .ToListAsync(cancellationToken);

        if (completed.Count == 0)
        {
            return new StudentDashboardStatsDto();
        }

        var scoredCount = completed.Count;
        var avgScore = Math.Round(completed.Average(a => a.Score ?? 0.0), 2);
        var passedCount = completed.Count(a => a.Passed == true);
        var passRate = Math.Round((double)passedCount / scoredCount * 100.0, 2);

        var totalMinutes = completed.Sum(a =>
        {
            var end = a.SubmittedAt ?? a.Deadline;
            var minutes = (end - a.StartTime).TotalMinutes;
            return minutes > 0 ? minutes : 0.0;
        });

        return new StudentDashboardStatsDto
        {
            AverageScore = avgScore,
            PassRate = passRate,
            TotalTimeSpentMinutes = Math.Round(totalMinutes, 2),
            TotalCompletedAttempts = scoredCount
        };
    }
}
