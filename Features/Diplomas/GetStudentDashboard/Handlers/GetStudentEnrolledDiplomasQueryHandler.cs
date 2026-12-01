using exam_system.Common.Enums;
using exam_system.Domain.Entities.Diplomas;
using exam_system.Dtos;
using exam_system.Features.Diplomas.GetStudentDashboard.Queries;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Features.Diplomas.GetStudentDashboard.Handlers;

public class GetStudentEnrolledDiplomasQueryHandler
    : IRequestHandler<GetStudentEnrolledDiplomasQuery, List<StudentDashboardDiplomaDto>>
{
    private readonly IGenericRepository<StudentEnrollment> _enrollments;

    public GetStudentEnrolledDiplomasQueryHandler(IGenericRepository<StudentEnrollment> enrollments)
    {
        _enrollments = enrollments;
    }

    public async Task<List<StudentDashboardDiplomaDto>> Handle(
        GetStudentEnrolledDiplomasQuery request,
        CancellationToken cancellationToken)
    {
        return await _enrollments
            .Get(e => !e.IsDeleted
                   && e.StudentId == request.StudentId
                   && !e.Diploma.IsDeleted
                   && e.Diploma.Quizzes.Any(q => !q.IsDeleted && q.Status == QuizStatus.Published))
            .AsNoTracking()
            .OrderByDescending(e => e.EnrolledAt)
            .Select(e => new StudentDashboardDiplomaDto
            {
                DiplomaId = e.DiplomaId,
                Title = e.Diploma.Title,
                Description = e.Diploma.Description,
                EnrolledAt = e.EnrolledAt,
                TotalQuizzes = e.Diploma.Quizzes.Count(q => !q.IsDeleted && q.Status == QuizStatus.Published),
                CompletedQuizzes = e.Diploma.Quizzes.Count(q =>
                    !q.IsDeleted &&
                    q.Status == QuizStatus.Published &&
                    q.Attempts.Any(a =>
                        !a.IsDeleted &&
                        a.StudentId == request.StudentId &&
                        (a.Status == AttemptStatus.Submitted || a.Status == AttemptStatus.TimedOut)))
            })
            .ToListAsync(cancellationToken);
    }
}
