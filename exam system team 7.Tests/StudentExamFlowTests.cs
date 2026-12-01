using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using exam_system.Persistence.Context;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace exam_system.Tests;

// End-to-End integration tests covering Admin Content creation/publishing, Student Diploma browsing/enrollment,
// Quiz Attempt lifecycle (Start -> Resume -> Answer UPSERT -> Mid-attempt Results block -> Submit -> Results -> History -> Dashboard),
// Deadline Auto-Submit (410 Gone + TimedOut scoring), and Admin Dashboard snapshot.
public class StudentExamFlowTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory;

    public StudentExamFlowTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
            builder.UseEnvironment(Microsoft.Extensions.Hosting.Environments.Development));
    }

    public async Task InitializeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();

        var logger = scope.ServiceProvider.GetRequiredService<ILogger<StudentExamFlowTests>>();
        await AppDbContextSeed.SeedAsync(db, logger);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<HttpClient> AuthenticatedClientAsync(string email, string password)
    {
        var loginClient = _factory.CreateClient();
        var response = await loginClient.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<Envelope<LoginPayload>>();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Data!.AccessToken);
        return client;
    }

    [Fact]
    public async Task EndToEnd_AdminPublishesQuiz_And_StudentCompletesExamLifecycle()
    {
        var admin = await AuthenticatedClientAsync("admin@examsystem.com", "Admin@123456");
        var student = await AuthenticatedClientAsync("john.doe@student.com", "Student@123456");

        // 1. Admin creates a fresh Diploma
        var uniqueTitle = $"Cloud Native Track {Guid.NewGuid():N}"[..36];
        var createDiplomaRes = await admin.PostAsJsonAsync("/api/admin/diplomas", new
        {
            title = uniqueTitle,
            description = "End-to-end integration test diploma."
        });
        Assert.Equal(HttpStatusCode.Created, createDiplomaRes.StatusCode);

        Guid diplomaId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            diplomaId = await db.Diplomas
                .Where(d => d.Title == uniqueTitle)
                .Select(d => d.Id)
                .FirstAsync();
        }

        // Before publishing any quiz, diploma is invisible to students (404 on detail & enroll)
        Assert.Equal(HttpStatusCode.NotFound, (await student.GetAsync($"/api/diplomas/{diplomaId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await student.PostAsync($"/api/diplomas/{diplomaId}/enroll", null)).StatusCode);

        // 2. Admin creates a Quiz under the Diploma
        var createQuizRes = await admin.PostAsJsonAsync("/api/admin/quizzes", new
        {
            diplomaId,
            title = "Kubernetes Fundamentals",
            instructions = "Choose the best answer.",
            durationMinutes = 20,
            passScore = 50,
            maxAttempts = 2,
            startDate = DateTime.UtcNow,
            endDate = DateTime.UtcNow.AddDays(7)
        });
        createQuizRes.EnsureSuccessStatusCode();
        var quizEnvelope = await createQuizRes.Content.ReadFromJsonAsync<Envelope<Guid>>();
        var quizId = quizEnvelope!.Data;

        // 3. Admin adds 2 Questions with Options
        var q1Res = await admin.PostAsJsonAsync($"/api/admin/questions/{quizId}/questions", new
        {
            text = "What is the smallest deployable unit in Kubernetes?",
            explanation = "A Pod wraps one or more containers sharing network and storage.",
            orderIndex = 1,
            options = new[]
            {
                new { optionText = "Pod", isCorrect = true },
                new { optionText = "Node", isCorrect = false }
            }
        });
        q1Res.EnsureSuccessStatusCode();

        var q2Res = await admin.PostAsJsonAsync($"/api/admin/questions/{quizId}/questions", new
        {
            text = "Which component stores cluster state in Kubernetes?",
            explanation = "etcd is the consistent key-value store backing Kubernetes.",
            orderIndex = 2,
            options = new[]
            {
                new { optionText = "etcd", isCorrect = true },
                new { optionText = "kube-proxy", isCorrect = false }
            }
        });
        q2Res.EnsureSuccessStatusCode();

        // 4. Admin runs publish-check then publishes the Quiz
        var checkRes = await admin.GetAsync($"/api/admin/quizzes/{quizId}/publish-check");
        Assert.Equal(HttpStatusCode.OK, checkRes.StatusCode);

        var publishRes = await admin.PatchAsync($"/api/admin/quizzes/{quizId}/publish", null);
        Assert.Equal(HttpStatusCode.OK, publishRes.StatusCode);

        // 5. Student views Diploma Detail & Enrolls (duplicate enroll -> 409)
        var detailRes = await student.GetAsync($"/api/diplomas/{diplomaId}");
        Assert.Equal(HttpStatusCode.OK, detailRes.StatusCode);
        var detailBody = await detailRes.Content.ReadFromJsonAsync<Envelope<DiplomaDetailPayload>>();
        Assert.Single(detailBody!.Data!.Quizzes);
        Assert.True(detailBody.Data.Quizzes[0].CanAttempt);

        var enrollRes = await student.PostAsync($"/api/diplomas/{diplomaId}/enroll", null);
        Assert.True(enrollRes.IsSuccessStatusCode);

        var duplicateEnrollRes = await student.PostAsync($"/api/diplomas/{diplomaId}/enroll", null);
        Assert.Equal(HttpStatusCode.Conflict, duplicateEnrollRes.StatusCode);

        // 6. Student starts Quiz Attempt (and starting again resumes the SAME attempt)
        var startRes = await student.PostAsync($"/api/quizzes/{quizId}/attempts", null);
        Assert.Equal(HttpStatusCode.OK, startRes.StatusCode);
        var startBody = await startRes.Content.ReadFromJsonAsync<Envelope<StartQuizPayload>>();
        var attemptId = startBody!.Data!.AttemptId;
        Assert.Equal(2, startBody.Data.Questions.Count);

        var resumeRes = await student.PostAsync($"/api/quizzes/{quizId}/attempts", null);
        var resumeBody = await resumeRes.Content.ReadFromJsonAsync<Envelope<StartQuizPayload>>();
        Assert.Equal(attemptId, resumeBody!.Data!.AttemptId);

        // 7. Requesting results while InProgress is blocked with 409
        var midAttemptResultsRes = await student.GetAsync($"/api/attempts/{attemptId}/results");
        Assert.Equal(HttpStatusCode.Conflict, midAttemptResultsRes.StatusCode);

        // 8. Check remaining time (> 0)
        var timeRes = await student.GetAsync($"/api/attempts/{attemptId}/time-remaining");
        Assert.Equal(HttpStatusCode.OK, timeRes.StatusCode);

        // 9. Answer Q1 wrong first, then overwrite Q1 with correct option (UPSERT), and leave Q2 wrong -> 50% (PassScore=50 -> Passed=true)
        var podQuestion = startBody.Data.Questions.Single(q => q.Text.Contains("smallest deployable"));
        var etcdQuestion = startBody.Data.Questions.Single(q => q.Text.Contains("cluster state"));

        var wrongPodOpt = podQuestion.Options.Single(o => o.OptionText == "Node").Id;
        var rightPodOpt = podQuestion.Options.Single(o => o.OptionText == "Pod").Id;
        var wrongEtcdOpt = etcdQuestion.Options.Single(o => o.OptionText == "kube-proxy").Id;

        var ans1First = await student.PostAsJsonAsync($"/api/attempts/{attemptId}/answers",
            new { questionId = podQuestion.Id, selectedOptionId = wrongPodOpt });
        Assert.Equal(HttpStatusCode.OK, ans1First.StatusCode);

        var ans1Overwrite = await student.PostAsJsonAsync($"/api/attempts/{attemptId}/answers",
            new { questionId = podQuestion.Id, selectedOptionId = rightPodOpt });
        Assert.Equal(HttpStatusCode.OK, ans1Overwrite.StatusCode);

        var ans2 = await student.PostAsJsonAsync($"/api/attempts/{attemptId}/answers",
            new { questionId = etcdQuestion.Id, selectedOptionId = wrongEtcdOpt });
        Assert.Equal(HttpStatusCode.OK, ans2.StatusCode);

        // 10. Submit Attempt -> Score = 50, Passed = true; second submit -> 409
        var submitRes = await student.PostAsync($"/api/attempts/{attemptId}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitRes.StatusCode);
        var submitBody = await submitRes.Content.ReadFromJsonAsync<Envelope<SubmitPayload>>();
        Assert.Equal(50.0, submitBody!.Data!.Score);
        Assert.True(submitBody.Data.Passed);
        Assert.Equal(1, submitBody.Data.CorrectAnswers);

        var doubleSubmitRes = await student.PostAsync($"/api/attempts/{attemptId}/submit", null);
        Assert.Equal(HttpStatusCode.Conflict, doubleSubmitRes.StatusCode);

        // 11. View Results -> 200 with explanations & correct answers
        var resultsRes = await student.GetAsync($"/api/attempts/{attemptId}/results");
        Assert.Equal(HttpStatusCode.OK, resultsRes.StatusCode);
        var resultsBody = await resultsRes.Content.ReadFromJsonAsync<Envelope<ResultsPayload>>();
        Assert.Equal(50.0, resultsBody!.Data!.Score);
        Assert.Equal(2, resultsBody.Data.Questions.Count);
        Assert.All(resultsBody.Data.Questions, q => Assert.False(string.IsNullOrWhiteSpace(q.Explanation)));

        // 12. Attempt History & Student Dashboard & Admin Dashboard all reflect real data
        var historyRes = await student.GetAsync("/api/students/me/attempts?pageIndex=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, historyRes.StatusCode);

        var studentDashRes = await student.GetAsync("/api/students/me/dashboard");
        Assert.Equal(HttpStatusCode.OK, studentDashRes.StatusCode);
        var studentDash = await studentDashRes.Content.ReadFromJsonAsync<Envelope<StudentDashPayload>>();
        Assert.Contains(studentDash!.Data!.EnrolledDiplomas, d => d.DiplomaId == diplomaId);
        Assert.Contains(studentDash.Data.RecentAttempts, a => a.AttemptId == attemptId);

        var adminDashRes = await admin.GetAsync("/api/admin/dashboard");
        Assert.Equal(HttpStatusCode.OK, adminDashRes.StatusCode);
        var adminDash = await adminDashRes.Content.ReadFromJsonAsync<Envelope<AdminDashPayload>>();
        Assert.True(adminDash!.Data!.TotalRegistredUsers >= 4);
        Assert.True(adminDash.Data.TotalActiveUsers >= 1);
    }

    [Fact]
    public async Task AnswerAfterDeadline_Returns410Gone_AndAutoSubmitsAttemptAsTimedOut()
    {
        var admin = await AuthenticatedClientAsync("admin@examsystem.com", "Admin@123456");
        var student = await AuthenticatedClientAsync("sarah.connor@student.com", "Student@123456");

        // Create & publish a quick 1-question quiz
        var createQuizRes = await admin.PostAsJsonAsync("/api/admin/quizzes", new
        {
            diplomaId = Guid.Parse("d2222222-2222-2222-2222-222222222222"),
            title = $"Timed Quiz {Guid.NewGuid():N}"[..24],
            durationMinutes = 10,
            passScore = 60,
            startDate = DateTime.UtcNow,
            endDate = DateTime.UtcNow.AddDays(5)
        });
        createQuizRes.EnsureSuccessStatusCode();
        var quizId = (await createQuizRes.Content.ReadFromJsonAsync<Envelope<Guid>>())!.Data;

        await admin.PostAsJsonAsync($"/api/admin/questions/{quizId}/questions", new
        {
            text = "Does server enforce quiz deadlines?",
            explanation = "Yes, deadlines are always validated server-side.",
            orderIndex = 1,
            options = new[]
            {
                new { optionText = "Yes", isCorrect = true },
                new { optionText = "No", isCorrect = false }
            }
        });
        await admin.PatchAsync($"/api/admin/quizzes/{quizId}/publish", null);

        // Start attempt, then expire its Deadline in DB
        var startRes = await student.PostAsync($"/api/quizzes/{quizId}/attempts", null);
        var startBody = await startRes.Content.ReadFromJsonAsync<Envelope<StartQuizPayload>>();
        var attemptId = startBody!.Data!.AttemptId;
        var questionId = startBody.Data.Questions[0].Id;
        var optionId = startBody.Data.Questions[0].Options[0].Id;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var attempt = await db.QuizAttempts.FirstAsync(a => a.Id == attemptId);
            attempt.Deadline = DateTime.UtcNow.AddSeconds(-5);
            await db.SaveChangesAsync();
        }

        // Submitting an answer after Deadline must return 410 Gone and transition attempt to TimedOut
        var lateAnswerRes = await student.PostAsJsonAsync(
            $"/api/attempts/{attemptId}/answers",
            new { questionId, selectedOptionId = optionId });
        Assert.Equal(HttpStatusCode.Gone, lateAnswerRes.StatusCode);

        var resultsRes = await student.GetAsync($"/api/attempts/{attemptId}/results");
        Assert.Equal(HttpStatusCode.OK, resultsRes.StatusCode);
        var results = await resultsRes.Content.ReadFromJsonAsync<Envelope<ResultsPayload>>();
        Assert.Equal("TimedOut", results!.Data!.Status);
        Assert.Equal(0.0, results.Data.Score);
    }

    private record Envelope<T>(bool Success, int StatusCode, string Message, T? Data);
    private record LoginPayload(string AccessToken, string RefreshToken);
    private record DiplomaDetailPayload(Guid Id, List<DiplomaQuizItem> Quizzes);
    private record DiplomaQuizItem(Guid Id, bool CanAttempt, bool IsResumable);
    private record StartQuizPayload(Guid AttemptId, List<QuizQuestionItem> Questions);
    private record QuizQuestionItem(Guid Id, string Text, List<QuizOptionItem> Options);
    private record QuizOptionItem(Guid Id, string OptionText);
    private record SubmitPayload(Guid AttemptId, double Score, bool Passed, int CorrectAnswers, int TotalQuestions);
    private record ResultsPayload(Guid AttemptId, string Status, double Score, bool Passed, List<QuestionResultPayload> Questions);
    private record QuestionResultPayload(Guid QuestionId, bool IsCorrect, string? Explanation);
    private record StudentDashPayload(List<EnrolledDiplomaItem> EnrolledDiplomas, List<RecentAttemptItem> RecentAttempts);
    private record EnrolledDiplomaItem(Guid DiplomaId);
    private record RecentAttemptItem(Guid AttemptId);
    private record AdminDashPayload(double TotalRegistredUsers, double TotalActiveUsers);
}
