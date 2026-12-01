namespace exam_system.Features.Diplomas.GetStudentDiplomaDetail.Dtos;

public class StudentDiplomaDetailDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsEnrolled { get; set; }
    public List<StudentDiplomaQuizDto> Quizzes { get; set; } = new();
}

public class StudentDiplomaQuizDto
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
