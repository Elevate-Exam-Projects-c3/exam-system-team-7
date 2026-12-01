using exam_system.Features.Diplomas.CommonQueries.Queries;
using exam_system.Features.Diplomas.EnrollDiploma.Commands;
using exam_system.Features.Diplomas.EnrollDiploma.Orchestrators;
using exam_system.Features.Diplomas.EnrollDiploma.Queries;
using exam_system.Features.Identity.Shared.Queries;
using exam_system.Features.Shared;
using MediatR;

namespace exam_system.Features.Diplomas.EnrollDiploma.Handlers
{
    public class EnrollDiplomaOrchestratorHandler : IRequestHandler<EnrollDiplomaOrchestrator, RequestResponse<bool>>
    {
        private readonly IMediator _mediator;

        public EnrollDiplomaOrchestratorHandler(IMediator mediator)
        {
            _mediator = mediator;
        }

        public async Task<RequestResponse<bool>> Handle(EnrollDiplomaOrchestrator request, CancellationToken cancellationToken)
        {
            var studentId = await _mediator.Send(new GetStudentIdByUserIdQuery(request.UserId), cancellationToken);
            if (!studentId.HasValue)
            {
                return RequestResponse<bool>.Fail("Student profile not found.", 403);
            }

            // EXAM-12 AC: Enrollment is only permitted against a diploma with at least one published quiz.
            var isPublishedDiploma = await _mediator.Send(new HasPublishedQuizQuery(request.DiplomaId), cancellationToken);
            if (!isPublishedDiploma)
            {
                return RequestResponse<bool>.Fail("Diploma not found.", 404);
            }

            var alreadyEnrolled = await _mediator.Send(
                new CheckStudentEnrollmentExistsQuery(studentId.Value, request.DiplomaId),
                cancellationToken);

            if (alreadyEnrolled)
            {
                return RequestResponse<bool>.Fail("Student is already enrolled in this diploma.", 409);
            }

            return await _mediator.Send(
                new CreateStudentEnrollmentCommand(studentId.Value, request.DiplomaId),
                cancellationToken);
        }
    }
}
