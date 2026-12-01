using exam_system.Features.Attempts.GetAttemptResults.Dtos;
using MediatR;

namespace exam_system.Features.Attempts.GetAttemptResults.Queries;

// Read-only projection building the full post-submission per-question breakdown.
public record GetAttemptResultsQuery(Guid AttemptId) : IRequest<AttemptResultsDto?>;
