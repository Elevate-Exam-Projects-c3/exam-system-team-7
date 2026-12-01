using exam_system.Dtos.Attempts;
using exam_system.Features.Attempts.GetAttemptHistory.Queries;
using exam_system.Features.Identity.Shared.Queries;
using exam_system.Features.Shared;
using FluentValidation;
using MediatR;

namespace exam_system.Features.Attempts.GetAttemptHistory.Orchestrators;

// EXAM-24: Resolves StudentId from JWT UserId and delegates to GetAttemptHistoryQuery.
public record GetAttemptHistoryOrchestrator(Guid UserId, int PageIndex = 1, int PageSize = 10)
    : IRequest<RequestResponse<PaginatedResult<AttemptHistoryRecordsDto>>>;

public class GetAttemptHistoryOrchestratorValidator : AbstractValidator<GetAttemptHistoryOrchestrator>
{
    public GetAttemptHistoryOrchestratorValidator()
    {
        RuleFor(x => x.PageIndex)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page index must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 50)
            .WithMessage("Page size must be between 1 and 50.");
    }
}

public class GetAttemptHistoryOrchestratorHandler
    : IRequestHandler<GetAttemptHistoryOrchestrator, RequestResponse<PaginatedResult<AttemptHistoryRecordsDto>>>
{
    private readonly IMediator _mediator;

    public GetAttemptHistoryOrchestratorHandler(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<RequestResponse<PaginatedResult<AttemptHistoryRecordsDto>>> Handle(
        GetAttemptHistoryOrchestrator request,
        CancellationToken cancellationToken)
    {
        var studentId = await _mediator.Send(new GetStudentIdByUserIdQuery(request.UserId), cancellationToken);
        if (!studentId.HasValue)
        {
            return RequestResponse<PaginatedResult<AttemptHistoryRecordsDto>>.Fail("Student profile not found.", 403);
        }

        return await _mediator.Send(
            new GetAttemptHistoryQuery(
                studentId.Value,
                new RequestPageDetailsDto { PageIndex = request.PageIndex, PageSize = request.PageSize }),
            cancellationToken);
    }
}
