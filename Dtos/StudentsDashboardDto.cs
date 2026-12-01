namespace exam_system.Dtos;

public class StudentsDashboardDto
{
    public double AverageScore { get; set; }
    public double PassRate { get; set; }
    public double TotalTimeSpentMinutes { get; set; }
    public int TotalCompletedAttempts { get; set; }
    public List<StudentDashboardDiplomaDto> EnrolledDiplomas { get; set; } = new();
    public List<StudentDashboardRecentAttemptDto> RecentAttempts { get; set; } = new();
}

public class StudentDashboardStatsDto
{
    public double AverageScore { get; set; }
    public double PassRate { get; set; }
    public double TotalTimeSpentMinutes { get; set; }
    public int TotalCompletedAttempts { get; set; }
}

public class StudentDashboardDiplomaDto
{
    public Guid DiplomaId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime EnrolledAt { get; set; }
    public int TotalQuizzes { get; set; }
    public int CompletedQuizzes { get; set; }
}

public class StudentDashboardRecentAttemptDto
{
    public Guid AttemptId { get; set; }
    public Guid QuizId { get; set; }
    public string QuizTitle { get; set; } = string.Empty;
    public string DiplomaTitle { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public double? Score { get; set; }
    public bool? Passed { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
}
