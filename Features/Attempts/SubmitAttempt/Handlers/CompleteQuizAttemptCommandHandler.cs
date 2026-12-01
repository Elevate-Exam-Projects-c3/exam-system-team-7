using exam_system.Common.Enums;
using exam_system.Domain.Entities.Attempts;
using exam_system.Features.Attempts.SubmitAttempt.Commands;
using exam_system.Features.Shared;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Features.Attempts.SubmitAttempt.Handlers;

public class CompleteQuizAttemptCommandHandler
    : IRequestHandler<CompleteQuizAttemptCommand, RequestResponse<bool>>
{
    private readonly IGenericRepository<QuizAttempt> _attempts;
    private readonly IUnitOfWork _unitOfWork;

    public CompleteQuizAttemptCommandHandler(
        IGenericRepository<QuizAttempt> attempts,
        IUnitOfWork unitOfWork)
    {
        _attempts = attempts;
        _unitOfWork = unitOfWork;
    }

    public async Task<RequestResponse<bool>> Handle(
        CompleteQuizAttemptCommand request,
        CancellationToken cancellationToken)
    {
        var attempt = await _attempts
            .Get(a => a.Id == request.AttemptId && !a.IsDeleted)
            .FirstOrDefaultAsync(cancellationToken);

        if (attempt is null)
        {
            return RequestResponse<bool>.Fail("Attempt not found.", 404);
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            return RequestResponse<bool>.Fail("Attempt is already finalized.", 409);
        }

        attempt.Status = request.Status;
        attempt.Score = request.Score;
        attempt.Passed = request.Passed;
        attempt.SubmittedAt = request.SubmittedAt;
        attempt.UpdatedAt = DateTime.UtcNow;

        _attempts.Update(attempt);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return RequestResponse<bool>.Ok(true);
    }
}
