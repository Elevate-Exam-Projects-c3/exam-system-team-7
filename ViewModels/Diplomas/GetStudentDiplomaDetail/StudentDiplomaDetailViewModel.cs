namespace exam_system.ViewModels.Diplomas.GetStudentDiplomaDetail;

public class StudentDiplomaDetailViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsEnrolled { get; set; }
    public List<StudentDiplomaQuizViewModel> Quizzes { get; set; } = new();
}

public class StudentDiplomaQuizViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Instructions { get; set; }
    public int DurationMinutes { get; set; }
    public int PassScore { get; set; }
    public int? MaxAttempts { get; set; }
    public int AttemptsUsed { get; set; }
    public bool CanAttempt { get; set; }
    public bool IsResumable { get; set; }
    public Guid? InProgressAttemptId { get; set; }
}
