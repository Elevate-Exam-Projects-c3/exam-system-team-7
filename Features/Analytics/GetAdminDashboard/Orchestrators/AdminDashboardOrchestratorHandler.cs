using exam_system.Features.Analytics.GetAdminDashboard.Queries;
using exam_system.Features.Shared;
using MediatR;
using Microsoft.Extensions.Caching.Memory;

namespace exam_system.Features.Analytics.GetAdminDashboard.Orchestrators
{
    public class AdminDashboardOrchestratorHandler : IRequestHandler<AdminDashboardOrchestrator, AdminDashoardDto>
    {
        private const string CacheKey = "admin-dashboard-snapshot";
        private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

        private readonly IMediator _mediator;
        private readonly IMemoryCache _cache;

        public AdminDashboardOrchestratorHandler(IMediator mediator, IMemoryCache cache)
        {
            _mediator = mediator;
            _cache = cache;
        }

        public async Task<AdminDashoardDto> Handle(AdminDashboardOrchestrator request, CancellationToken cancellationToken)
        {
            if (_cache.TryGetValue<AdminDashoardDto>(CacheKey, out var cached) && cached is not null)
            {
                return cached;
            }

            double numberOfRegistredUsers = await _mediator.Send(new GetAllRegisteredUserNumberQuery(), cancellationToken);
            double numberOfActiveUsersToday = await _mediator.Send(new GetActiveUsersTodayQuery(), cancellationToken);
            double numberOfAllQuizes = await _mediator.Send(new GetAllQuizesNumberQuery(), cancellationToken);
            double numberOfAllDiplomas = await _mediator.Send(new GetAllDiplomasNubmerQuery(), cancellationToken);
            double averagePassRate = await _mediator.Send(new GetAveragePassRateQuery(), cancellationToken);
            double totalNumberOfAttempts = await _mediator.Send(new GetTotalAttemptsQuery(), cancellationToken);

            var snapshot = new AdminDashoardDto
            {
                TotalRegistredUsers = numberOfRegistredUsers,
                TotalActiveUsers = numberOfActiveUsersToday,
                TotalNumberOfQuizes = numberOfAllQuizes,
                TotalNumberOfDiplomas = numberOfAllDiplomas,
                AveragePassRate = averagePassRate,
                TotalAttembts = totalNumberOfAttempts
            };

            _cache.Set(CacheKey, snapshot, CacheTtl);
            return snapshot;
        }
    }
}
