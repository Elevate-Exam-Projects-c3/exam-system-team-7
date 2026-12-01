namespace exam_system.ViewModels.Attempts;

public class SubmitQuestionAnswerRequestViewModel
{
    public Guid QuestionId { get; set; }
    public Guid? SelectedOptionId { get; set; }
}

public class AnswerSavedViewModel
{
    public Guid AnswerId { get; set; }
    public Guid AttemptId { get; set; }
    public Guid QuestionId { get; set; }
    public Guid? SelectedOptionId { get; set; }
    public DateTime AnsweredAt { get; set; }
}
