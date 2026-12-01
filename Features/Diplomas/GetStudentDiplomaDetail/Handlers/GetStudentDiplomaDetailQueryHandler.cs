using exam_system.Common.Enums;
using exam_system.Domain.Entities.Diplomas;
using exam_system.Features.Diplomas.GetStudentDiplomaDetail.Dtos;
using exam_system.Features.Diplomas.GetStudentDiplomaDetail.Queries;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Features.Diplomas.GetStudentDiplomaDetail.Handlers;

public class GetStudentDiplomaDetailQueryHandler
    : IRequestHandler<GetStudentDiplomaDetailQuery, StudentDiplomaDetailDto?>
{
    private readonly IGenericRepository<Diploma> _diplomas;

    public GetStudentDiplomaDetailQueryHandler(IGenericRepository<Diploma> diplomas)
    {
        _diplomas = diplomas;
    }

    public async Task<StudentDiplomaDetailDto?> Handle(
        GetStudentDiplomaDetailQuery request,
        CancellationToken cancellationToken)
    {
        var diploma = await _diplomas
            .Get(d => d.Id == request.DiplomaId
                   && !d.IsDeleted
                   && d.Quizzes.Any(q => !q.IsDeleted && q.Status == QuizStatus.Published))
            .AsNoTracking()
            .Select(d => new StudentDiplomaDetailDto
            {
                Id = d.Id,
                Title = d.Title,
                Description = d.Description,
                IsEnrolled = d.Enrollments.Any(e => !e.IsDeleted && e.StudentId == request.StudentId),
                Quizzes = d.Quizzes
                    .Where(q => !q.IsDeleted && q.Status == QuizStatus.Published)
                    .OrderBy(q => q.CreatedAt)
                    .Select(q => new StudentDiplomaQuizDto
                    {
                        Id = q.Id,
                        Title = q.Title,
                        Instructions = q.Instructions,
                        DurationMinutes = q.DurationMinutes,
                        PassScore = q.PassScore ?? 60,
                        MaxAttempts = q.MaxAttempts,
                        AttemptsUsed = q.Attempts.Count(a =>
                            !a.IsDeleted &&
                            a.StudentId == request.StudentId &&
                            (a.Status == AttemptStatus.Submitted || a.Status == AttemptStatus.TimedOut)),
                        InProgressAttemptId = q.Attempts
                            .Where(a => !a.IsDeleted && a.StudentId == request.StudentId && a.Status == AttemptStatus.InProgress)
                            .Select(a => (Guid?)a.Id)
                            .FirstOrDefault()
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (diploma is null)
        {
            return null;
        }

        foreach (var quiz in diploma.Quizzes)
        {
            quiz.IsResumable = quiz.InProgressAttemptId.HasValue;
            quiz.CanAttempt = !quiz.IsResumable &&
                              (!quiz.MaxAttempts.HasValue || quiz.AttemptsUsed < quiz.MaxAttempts.Value);
        }

        return diploma;
    }
}
