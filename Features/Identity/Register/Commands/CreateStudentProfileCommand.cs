using MediatR;
using exam_system.Features.Shared;

namespace exam_system.Features.Identity.Register.Commands;

// Single-entity write: creates the Student profile row linked to a newly registered ApplicationUser.
public record CreateStudentProfileCommand(Guid UserId) : IRequest<RequestResponse<Guid>>;
