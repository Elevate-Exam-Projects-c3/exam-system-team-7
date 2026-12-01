using exam_system.Domain.Entities.Identity;
using exam_system.Features.Analytics.GetAdminDashboard.Queries;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Features.Analytics.GetAdminDashboard.Handlers
{
    public class GetAllRegistredUsersNumbersQueryHandler : IRequestHandler<GetAllRegisteredUserNumberQuery, int>
    {
        private readonly IGenericRepository<ApplicationUser> _users;

        public GetAllRegistredUsersNumbersQueryHandler(IGenericRepository<ApplicationUser> users)
        {
            _users = users;
        }

        public async Task<int> Handle(GetAllRegisteredUserNumberQuery request, CancellationToken cancellationToken)
        {
            return await _users
                .Get(u => !u.IsDeleted)
                .AsNoTracking()
                .CountAsync(cancellationToken);
        }
    }
}
