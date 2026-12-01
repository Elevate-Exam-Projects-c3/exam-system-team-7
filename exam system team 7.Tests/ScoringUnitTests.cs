using exam_system.Common.Enums;
using exam_system.Features.Attempts.SubmitAttempt.Commands;
using exam_system.Features.Attempts.SubmitAttempt.Dtos;
using exam_system.Features.Attempts.SubmitAttempt.Orchestrators;
using exam_system.Features.Attempts.SubmitAttempt.Queries;
using exam_system.Features.Shared;
using exam_system.Persistence.DataAccess;
using MediatR;
using Xunit;

namespace exam_system.Tests;

// Pure unit tests for FinalizeAttemptOrchestrator proving CQRS Orchestrator testability
// (only IMediator + IUnitOfWork are mocked — zero database or repository dependencies).
public class ScoringUnitTests
{
    [Theory]
    [InlineData(4, 4, 70, 100.0, true)]
    [InlineData(3, 4, 70, 75.0, true)]
    [InlineData(2, 4, 70, 50.0, false)]
    [InlineData(0, 4, 60, 0.0, false)]
    [InlineData(3, 5, 60, 60.0, true)] // exact threshold passes
    public async Task FinalizeAttempt_ComputesExpectedScoreAndPassOutcome(
        int correctCount,
        int totalQuestions,
        int passScore,
        double expectedScore,
        bool expectedPassed)
    {
        var attemptId = Guid.NewGuid();
        var quizId = Guid.NewGuid();

        var answers = Enumerable.Range(0, totalQuestions)
            .Select(i => new AnswerEvaluationItemDto(Guid.NewGuid(), i < correctCount))
            .ToList();

        var fakeMediator = new FakeScoringMediator(new AttemptScoringDataDto
        {
            AttemptId = attemptId,
            QuizId = quizId,
            PassScore = passScore,
            TotalQuestions = totalQuestions,
            Answers = answers
        });
        var fakeUow = new FakeUnitOfWork();

        var orchestrator = new FinalizeAttemptOrchestrator(fakeMediator, fakeUow);

        var response = await orchestrator.Handle(
            new FinalizeAttemptCommand(attemptId, AttemptStatus.Submitted),
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(expectedScore, response.Data!.Score);
        Assert.Equal(expectedPassed, response.Data.Passed);
        Assert.Equal(correctCount, response.Data.CorrectAnswers);
        Assert.Equal(totalQuestions, response.Data.TotalQuestions);
        Assert.True(fakeUow.Committed);
        Assert.False(fakeUow.RolledBack);
    }

    [Fact]
    public async Task FinalizeAttempt_WhenAttemptMissing_Returns404WithoutStartingTransaction()
    {
        var fakeMediator = new FakeScoringMediator(null);
        var fakeUow = new FakeUnitOfWork();

        var orchestrator = new FinalizeAttemptOrchestrator(fakeMediator, fakeUow);

        var response = await orchestrator.Handle(
            new FinalizeAttemptCommand(Guid.NewGuid(), AttemptStatus.TimedOut),
            CancellationToken.None);

        Assert.False(response.Success);
        Assert.Equal(404, response.StatusCode);
        Assert.False(fakeUow.Committed);
    }

    private sealed class FakeScoringMediator : IMediator
    {
        private readonly AttemptScoringDataDto? _scoringData;

        public FakeScoringMediator(AttemptScoringDataDto? scoringData)
        {
            _scoringData = scoringData;
        }

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            object? result = request switch
            {
                GetAttemptScoringDataQuery => _scoringData,
                UpdateAnswersCorrectnessCommand => RequestResponse<bool>.Ok(true),
                CompleteQuizAttemptCommand => RequestResponse<bool>.Ok(true),
                _ => throw new NotSupportedException($"Unexpected request: {request.GetType().Name}")
            };

            return Task.FromResult((TResponse)result!);
        }

        public Task<object?> Send(object request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task Publish(object notification, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification
            => Task.CompletedTask;
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public bool Committed { get; private set; }
        public bool RolledBack { get; private set; }

        public Task BeginTransactionAsync() => Task.CompletedTask;

        public Task CommitTransactionAsync()
        {
            Committed = true;
            return Task.CompletedTask;
        }

        public Task RollbackTransactionAsync()
        {
            RolledBack = true;
            return Task.CompletedTask;
        }

        public Task<int> SaveChangesAsync() => Task.FromResult(1);
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken) => Task.FromResult(1);
        public void Dispose() { }
    }
}
