using exam_system.Dtos.Diploma.BrowseDiplomas;
using exam_system.Features.Diplomas.BrowseDiplomas.Orchestrators;
using exam_system.Features.Diplomas.BrowseDiplomas.Queries;
using exam_system.Features.Identity.Shared.Queries;
using exam_system.Features.Shared;
using MediatR;

namespace exam_system.Features.Diplomas.BrowseDiplomas.Handlers;

public class BrowseDiplomasOrchestratorHandler
    : IRequestHandler<BrowseDiplomasOrchestrator, RequestResponse<PaginatedResult<BrowseDiplomaItemDto>>>
{
    private readonly IMediator _mediator;

    public BrowseDiplomasOrchestratorHandler(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<RequestResponse<PaginatedResult<BrowseDiplomaItemDto>>> Handle(
        BrowseDiplomasOrchestrator request,
        CancellationToken cancellationToken)
    {
        var studentId = await _mediator.Send(new GetStudentIdByUserIdQuery(request.UserId), cancellationToken);
        if (!studentId.HasValue)
        {
            return RequestResponse<PaginatedResult<BrowseDiplomaItemDto>>.Fail("Student profile not found.", 403);
        }

        return await _mediator.Send(
            new BrowseDiplomasQuery(studentId.Value, request.RequestDto),
            cancellationToken);
    }
}
