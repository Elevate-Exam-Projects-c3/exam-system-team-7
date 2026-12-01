using exam_system.Common.Enums;

namespace exam_system.Features.Attempts.SubmitAttempt.Dtos;

public record AnswerEvaluationItemDto(Guid AnswerId, bool IsCorrect);

public class AttemptScoringDataDto
{
    public Guid AttemptId { get; set; }
    public Guid QuizId { get; set; }
    public int PassScore { get; set; }
    public int TotalQuestions { get; set; }
    public List<AnswerEvaluationItemDto> Answers { get; set; } = new();
}

public class SubmitAttemptResultDto
{
    public Guid AttemptId { get; set; }
    public Guid QuizId { get; set; }
    public AttemptStatus Status { get; set; }
    public double Score { get; set; }
    public int PassScore { get; set; }
    public bool Passed { get; set; }
    public int CorrectAnswers { get; set; }
    public int TotalQuestions { get; set; }
    public DateTime SubmittedAt { get; set; }
}
