using exam_system.Features.Diplomas.GetStudentDiplomaDetail.Dtos;
using MediatR;

namespace exam_system.Features.Diplomas.GetStudentDiplomaDetail.Queries;

// Read-only projection for EXAM-10: returns null if diploma is missing, soft-deleted, or has 0 published quizzes.
public record GetStudentDiplomaDetailQuery(Guid DiplomaId, Guid StudentId)
    : IRequest<StudentDiplomaDetailDto?>;
