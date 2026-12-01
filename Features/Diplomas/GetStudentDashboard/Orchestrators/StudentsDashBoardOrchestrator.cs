using exam_system.Dtos;
using exam_system.Features.Shared;
using MediatR;

namespace exam_system.Features.Diplomas.GetStudentDashboard.Orchestrators;

public record StudentsDashBoardOrchestrator(Guid UserId)
    : IRequest<RequestResponse<StudentsDashboardDto>>;
