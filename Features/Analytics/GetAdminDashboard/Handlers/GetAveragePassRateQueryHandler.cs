using exam_system.Common.Enums;
using exam_system.Domain.Entities.Attempts;
using exam_system.Features.Analytics.GetAdminDashboard.Queries;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Features.Analytics.GetAdminDashboard.Handlers
{
    public class GetAveragePassRateQueryHandler : IRequestHandler<GetAveragePassRateQuery, double>
    {
        private readonly IGenericRepository<QuizAttempt> _genericRepository;

        public GetAveragePassRateQueryHandler(IGenericRepository<QuizAttempt> genericRepository)
        {
            _genericRepository = genericRepository;
        }

        public async Task<double> Handle(GetAveragePassRateQuery request, CancellationToken cancellationToken)
        {
            var scoredAttempts = _genericRepository
                .Get(e => !e.IsDeleted && (e.Status == AttemptStatus.Submitted || e.Status == AttemptStatus.TimedOut))
                .AsNoTracking();

            var totalAttempts = await scoredAttempts.CountAsync(cancellationToken);
            if (totalAttempts == 0)
            {
                return 0.0;
            }

            var passedAttempts = await scoredAttempts
                .Where(e => e.Passed == true)
                .CountAsync(cancellationToken);

            return Math.Round((double)passedAttempts / totalAttempts * 100.0, 2);
        }
    }
}
