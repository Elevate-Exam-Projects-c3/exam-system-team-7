namespace exam_system.Features.Attempts.GetAttemptResults.Dtos;

public class AttemptResultsDto
{
    public Guid AttemptId { get; set; }
    public Guid QuizId { get; set; }
    public string QuizTitle { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public double Score { get; set; }
    public int PassScore { get; set; }
    public bool Passed { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public List<QuestionResultItemDto> Questions { get; set; } = new();
}

public class QuestionResultItemDto
{
    public Guid QuestionId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public Guid? SelectedOptionId { get; set; }
    public string? SelectedOptionText { get; set; }
    public bool IsCorrect { get; set; }
    public Guid? CorrectOptionId { get; set; }
    public string? CorrectOptionText { get; set; }
    public string? Explanation { get; set; }
}
