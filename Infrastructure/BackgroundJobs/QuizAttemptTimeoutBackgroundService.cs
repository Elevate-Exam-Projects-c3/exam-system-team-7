using exam_system.Common.Enums;
using exam_system.Features.Attempts.SubmitAttempt.Orchestrators;
using exam_system.Persistence.Context;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Infrastructure.BackgroundJobs
{
    public class QuizAttemptTimeoutBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<QuizAttemptTimeoutBackgroundService> _logger;

        public QuizAttemptTimeoutBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<QuizAttemptTimeoutBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

                    var expiredAttemptIds = await context.QuizAttempts
                        .AsNoTracking()
                        .Where(x => !x.IsDeleted &&
                                    x.Status == AttemptStatus.InProgress &&
                                    x.Deadline < DateTime.UtcNow)
                        .Select(x => x.Id)
                        .ToListAsync(stoppingToken);

                    foreach (var attemptId in expiredAttemptIds)
                    {
                        await mediator.Send(
                            new FinalizeAttemptCommand(attemptId, AttemptStatus.TimedOut),
                            stoppingToken);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Error while auto-submitting expired quiz attempts.");
                }

                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }
}
