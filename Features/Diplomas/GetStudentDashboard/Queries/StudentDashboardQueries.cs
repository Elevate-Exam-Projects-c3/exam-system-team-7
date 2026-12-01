using exam_system.Dtos;
using MediatR;

namespace exam_system.Features.Diplomas.GetStudentDashboard.Queries;

public record GetStudentEnrolledDiplomasQuery(Guid StudentId)
    : IRequest<List<StudentDashboardDiplomaDto>>;

public record GetStudentRecentAttemptsQuery(Guid StudentId, int Limit = 5)
    : IRequest<List<StudentDashboardRecentAttemptDto>>;

public record GetStudentAggregateStatsQuery(Guid StudentId)
    : IRequest<StudentDashboardStatsDto>;
