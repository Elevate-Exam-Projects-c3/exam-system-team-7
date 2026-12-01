namespace exam_system.Features.Attempts.SubmitQuestionAnswer.Dtos;

public record QuestionOptionValidationDto(bool QuestionBelongsToQuiz, bool OptionBelongsToQuestion);

public class AnswerSavedDto
{
    public Guid AnswerId { get; set; }
    public Guid AttemptId { get; set; }
    public Guid QuestionId { get; set; }
    public Guid? SelectedOptionId { get; set; }
    public DateTime AnsweredAt { get; set; }
}
