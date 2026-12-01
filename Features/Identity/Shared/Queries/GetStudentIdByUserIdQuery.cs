using MediatR;

namespace exam_system.Features.Identity.Shared.Queries;

// Resolves the 1-to-1 Student.Id from the authenticated ApplicationUser.Id.
public record GetStudentIdByUserIdQuery(Guid UserId) : IRequest<Guid?>;
