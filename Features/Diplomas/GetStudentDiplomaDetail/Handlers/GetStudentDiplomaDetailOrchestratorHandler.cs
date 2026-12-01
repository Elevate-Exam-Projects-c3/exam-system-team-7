using exam_system.Features.Diplomas.GetStudentDiplomaDetail.Dtos;
using exam_system.Features.Diplomas.GetStudentDiplomaDetail.Orchestrators;
using exam_system.Features.Diplomas.GetStudentDiplomaDetail.Queries;
using exam_system.Features.Identity.Shared.Queries;
using exam_system.Features.Shared;
using MediatR;

namespace exam_system.Features.Diplomas.GetStudentDiplomaDetail.Handlers;

public class GetStudentDiplomaDetailOrchestratorHandler
    : IRequestHandler<GetStudentDiplomaDetailOrchestrator, RequestResponse<StudentDiplomaDetailDto>>
{
    private readonly IMediator _mediator;

    public GetStudentDiplomaDetailOrchestratorHandler(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<RequestResponse<StudentDiplomaDetailDto>> Handle(
        GetStudentDiplomaDetailOrchestrator request,
        CancellationToken cancellationToken)
    {
        var studentId = await _mediator.Send(new GetStudentIdByUserIdQuery(request.UserId), cancellationToken);
        if (!studentId.HasValue)
        {
            return RequestResponse<StudentDiplomaDetailDto>.Fail("Student profile not found.", 403);
        }

        var detail = await _mediator.Send(
            new GetStudentDiplomaDetailQuery(request.DiplomaId, studentId.Value),
            cancellationToken);

        if (detail is null)
        {
            return RequestResponse<StudentDiplomaDetailDto>.Fail("Diploma not found.", 404);
        }

        return RequestResponse<StudentDiplomaDetailDto>.Ok(detail, "Diploma details retrieved successfully.");
    }
}
