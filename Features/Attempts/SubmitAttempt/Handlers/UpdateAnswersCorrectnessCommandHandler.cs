using exam_system.Domain.Entities.Attempts;
using exam_system.Features.Attempts.SubmitAttempt.Commands;
using exam_system.Features.Shared;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Features.Attempts.SubmitAttempt.Handlers;

public class UpdateAnswersCorrectnessCommandHandler
    : IRequestHandler<UpdateAnswersCorrectnessCommand, RequestResponse<bool>>
{
    private readonly IGenericRepository<StudentQuestionAnswer> _answers;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateAnswersCorrectnessCommandHandler(
        IGenericRepository<StudentQuestionAnswer> answers,
        IUnitOfWork unitOfWork)
    {
        _answers = answers;
        _unitOfWork = unitOfWork;
    }

    public async Task<RequestResponse<bool>> Handle(
        UpdateAnswersCorrectnessCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Evaluations.Count == 0)
        {
            return RequestResponse<bool>.Ok(true);
        }

        var map = request.Evaluations.ToDictionary(e => e.AnswerId, e => e.IsCorrect);

        var rows = await _answers
            .Get(a => a.AttemptId == request.AttemptId && !a.IsDeleted)
            .ToListAsync(cancellationToken);

        foreach (var row in rows)
        {
            if (map.TryGetValue(row.Id, out var isCorrect))
            {
                row.IsCorrect = isCorrect;
                row.UpdatedAt = DateTime.UtcNow;
                _answers.Update(row);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return RequestResponse<bool>.Ok(true);
    }
}
