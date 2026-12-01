using exam_system.Domain.Entities.Attempts;
using exam_system.Dtos.Attempts;
using exam_system.Features.Attempts.GetAttemptHistory.Queries;
using exam_system.Features.Shared;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Features.Attempts.GetAttemptHistory.Handlers
{
    public class GetAttemptHistoryQueryHandler
        : IRequestHandler<GetAttemptHistoryQuery, RequestResponse<PaginatedResult<AttemptHistoryRecordsDto>>>
    {
        private readonly IGenericRepository<QuizAttempt> _quizAttemptRepository;

        public GetAttemptHistoryQueryHandler(IGenericRepository<QuizAttempt> quizAttemptRepository)
        {
            _quizAttemptRepository = quizAttemptRepository;
        }

        public async Task<RequestResponse<PaginatedResult<AttemptHistoryRecordsDto>>> Handle(
            GetAttemptHistoryQuery request,
            CancellationToken cancellationToken)
        {
            var pageIndex = request.pageDetails.PageIndex <= 0 ? 1 : request.pageDetails.PageIndex;
            var pageSize = request.pageDetails.PageSize <= 0 ? 10 : request.pageDetails.PageSize;

            var attempts = _quizAttemptRepository.GetAll()
                .AsNoTracking()
                .Where(a => a.StudentId == request.studentId && !a.IsDeleted);

            var totalCount = await attempts.CountAsync(cancellationToken);

            var items = await attempts
                .OrderByDescending(a => a.SubmittedAt ?? a.StartTime)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .Select(a => new AttemptHistoryRecordsDto
                {
                    AttemptId = a.Id,
                    QuizId = a.QuizId,
                    QuizTitle = a.Quiz.Title,
                    Status = a.Status.ToString(),
                    Score = a.Score,
                    Passed = a.Passed,
                    SubmittedAt = a.SubmittedAt,
                    StartedAt = a.StartTime
                })
                .ToListAsync(cancellationToken);

            var result = PaginatedResult<AttemptHistoryRecordsDto>.Create(items, totalCount, pageIndex, pageSize);
            return RequestResponse<PaginatedResult<AttemptHistoryRecordsDto>>.Ok(result, "Attempt history retrieved successfully.");
        }
    }
}
