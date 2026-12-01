using MediatR;

namespace exam_system.Features.Diplomas.CommonQueries.Queries;

// Checks whether a non-deleted diploma exists AND currently has at least one published quiz.
public record HasPublishedQuizQuery(Guid DiplomaId) : IRequest<bool>;
