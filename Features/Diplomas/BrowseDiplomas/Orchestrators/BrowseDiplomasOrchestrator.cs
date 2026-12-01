using exam_system.Dtos.Diploma.BrowseDiplomas;
using exam_system.Features.Shared;
using MediatR;

namespace exam_system.Features.Diplomas.BrowseDiplomas.Orchestrators;

public record BrowseDiplomasOrchestrator(
    Guid UserId,
    BrowseDiplomasDto RequestDto
) : IRequest<RequestResponse<PaginatedResult<BrowseDiplomaItemDto>>>;
