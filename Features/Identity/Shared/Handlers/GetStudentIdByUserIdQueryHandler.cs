using MediatR;
using Microsoft.EntityFrameworkCore;
using exam_system.Domain.Entities.Identity;
using exam_system.Features.Identity.Shared.Queries;
using exam_system.Persistence.DataAccess;

namespace exam_system.Features.Identity.Shared.Handlers;

// Read-only projection mapping ApplicationUser.Id -> Student.Id.
public class GetStudentIdByUserIdQueryHandler
    : IRequestHandler<GetStudentIdByUserIdQuery, Guid?>
{
    private readonly IGenericRepository<Student> _students;

    public GetStudentIdByUserIdQueryHandler(IGenericRepository<Student> students)
    {
        _students = students;
    }

    public async Task<Guid?> Handle(GetStudentIdByUserIdQuery request, CancellationToken cancellationToken)
    {
        return await _students
            .Get(s => s.UserId == request.UserId && !s.IsDeleted)
            .AsNoTracking()
            .Select(s => (Guid?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
