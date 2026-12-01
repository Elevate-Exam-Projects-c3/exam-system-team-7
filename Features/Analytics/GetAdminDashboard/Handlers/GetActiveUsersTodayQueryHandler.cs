using exam_system.Features.Analytics.GetAdminDashboard.Queries;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RefreshTokenEntity = exam_system.Domain.Entities.Identity.RefreshToken;

namespace exam_system.Features.Analytics.GetAdminDashboard.Handlers;

public class GetActiveUsersTodayQueryHandler : IRequestHandler<GetActiveUsersTodayQuery, double>
{
    private readonly IGenericRepository<RefreshTokenEntity> _refreshTokens;

    public GetActiveUsersTodayQueryHandler(IGenericRepository<RefreshTokenEntity> refreshTokens)
    {
        _refreshTokens = refreshTokens;
    }

    public async Task<double> Handle(GetActiveUsersTodayQuery request, CancellationToken cancellationToken)
    {
        var startOfTodayUtc = DateTime.UtcNow.Date;

        var count = await _refreshTokens
            .Get(rt => !rt.IsDeleted && rt.CreatedAt >= startOfTodayUtc)
            .AsNoTracking()
            .Select(rt => rt.UserId)
            .Distinct()
            .CountAsync(cancellationToken);

        return count;
    }
}
