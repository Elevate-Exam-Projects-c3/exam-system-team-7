using MediatR;

namespace exam_system.Features.Analytics.GetAdminDashboard.Queries;

// Counts distinct users with login/session activity today (UTC date).
public record GetActiveUsersTodayQuery() : IRequest<double>;
