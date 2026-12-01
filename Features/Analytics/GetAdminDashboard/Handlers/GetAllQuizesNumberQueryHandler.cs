using exam_system.Domain.Entities.Quizzes;
using exam_system.Features.Analytics.GetAdminDashboard.Queries;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Features.Analytics.GetAdminDashboard.Handlers
{
    public class GetAllQuizesNumberQueryHandler : IRequestHandler<GetAllQuizesNumberQuery, double>
    {
        private readonly IGenericRepository<Quiz> _genericRepository;

        public GetAllQuizesNumberQueryHandler(IGenericRepository<Quiz> genericRepository)
        {
            _genericRepository = genericRepository;
        }

        public async Task<double> Handle(GetAllQuizesNumberQuery request, CancellationToken cancellationToken)
        {
            return await _genericRepository
                .Get(e => !e.IsDeleted)
                .AsNoTracking()
                .CountAsync(cancellationToken);
        }
    }
}
