using exam_system.Features.Attempts.SubmitQuestionAnswer.Dtos;
using exam_system.Features.Shared;
using MediatR;

namespace exam_system.Features.Attempts.SubmitQuestionAnswer.Commands;

// Single-entity UPSERT on the unique (AttemptId, QuestionId) pair.
public record UpsertStudentQuestionAnswerCommand(
    Guid AttemptId,
    Guid QuestionId,
    Guid? SelectedOptionId
) : IRequest<RequestResponse<AnswerSavedDto>>;
