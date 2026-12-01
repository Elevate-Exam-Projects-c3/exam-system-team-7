namespace exam_system.ViewModels.Attempts;

public class SubmitAttemptViewModel
{
    public Guid AttemptId { get; set; }
    public Guid QuizId { get; set; }
    public string Status { get; set; } = string.Empty;
    public double Score { get; set; }
    public int PassScore { get; set; }
    public bool Passed { get; set; }
    public int CorrectAnswers { get; set; }
    public int TotalQuestions { get; set; }
    public DateTime SubmittedAt { get; set; }
}
