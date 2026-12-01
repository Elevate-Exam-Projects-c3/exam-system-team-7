using exam_system.Features.Attempts.SubmitAttempt.Dtos;
using MediatR;

namespace exam_system.Features.Attempts.SubmitAttempt.Queries;

// Read-only projection supplying everything needed to compute an attempt's score.
public record GetAttemptScoringDataQuery(Guid AttemptId) : IRequest<AttemptScoringDataDto?>;
