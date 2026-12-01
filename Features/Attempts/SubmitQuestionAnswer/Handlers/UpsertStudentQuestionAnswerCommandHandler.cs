using exam_system.Domain.Entities.Attempts;
using exam_system.Features.Attempts.SubmitQuestionAnswer.Commands;
using exam_system.Features.Attempts.SubmitQuestionAnswer.Dtos;
using exam_system.Features.Shared;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Features.Attempts.SubmitQuestionAnswer.Handlers;

public class UpsertStudentQuestionAnswerCommandHandler
    : IRequestHandler<UpsertStudentQuestionAnswerCommand, RequestResponse<AnswerSavedDto>>
{
    private readonly IGenericRepository<StudentQuestionAnswer> _answers;
    private readonly IUnitOfWork _unitOfWork;

    public UpsertStudentQuestionAnswerCommandHandler(
        IGenericRepository<StudentQuestionAnswer> answers,
        IUnitOfWork unitOfWork)
    {
        _answers = answers;
        _unitOfWork = unitOfWork;
    }

    public async Task<RequestResponse<AnswerSavedDto>> Handle(
        UpsertStudentQuestionAnswerCommand request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var existing = await _answers
            .Get(a => a.AttemptId == request.AttemptId && a.QuestionId == request.QuestionId && !a.IsDeleted)
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is not null)
        {
            existing.SelectedOptionId = request.SelectedOptionId;
            existing.AnsweredAt = now;
            existing.UpdatedAt = now;
            _answers.Update(existing);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return RequestResponse<AnswerSavedDto>.Ok(
                new AnswerSavedDto
                {
                    AnswerId = existing.Id,
                    AttemptId = existing.AttemptId,
                    QuestionId = existing.QuestionId,
                    SelectedOptionId = existing.SelectedOptionId,
                    AnsweredAt = existing.AnsweredAt
                },
                "Answer updated successfully.");
        }

        var answer = new StudentQuestionAnswer
        {
            AttemptId = request.AttemptId,
            QuestionId = request.QuestionId,
            SelectedOptionId = request.SelectedOptionId,
            AnsweredAt = now
        };

        await _answers.AddAsync(answer);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return RequestResponse<AnswerSavedDto>.Ok(
            new AnswerSavedDto
            {
                AnswerId = answer.Id,
                AttemptId = answer.AttemptId,
                QuestionId = answer.QuestionId,
                SelectedOptionId = answer.SelectedOptionId,
                AnsweredAt = answer.AnsweredAt
            },
            "Answer saved successfully.");
    }
}
