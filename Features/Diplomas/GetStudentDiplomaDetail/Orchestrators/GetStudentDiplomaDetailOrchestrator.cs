using exam_system.Features.Diplomas.GetStudentDiplomaDetail.Dtos;
using exam_system.Features.Shared;
using MediatR;

namespace exam_system.Features.Diplomas.GetStudentDiplomaDetail.Orchestrators;

public record GetStudentDiplomaDetailOrchestrator(Guid DiplomaId, Guid UserId)
    : IRequest<RequestResponse<StudentDiplomaDetailDto>>;
