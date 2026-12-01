using exam_system.Common.Enums;
using exam_system.Domain.Entities.Diplomas;
using exam_system.Features.Diplomas.CommonQueries.Queries;
using exam_system.Persistence.DataAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace exam_system.Features.Diplomas.CommonQueries.Handler;

public class HasPublishedQuizQueryHandler : IRequestHandler<HasPublishedQuizQuery, bool>
{
    private readonly IGenericRepository<Diploma> _diplomas;

    public HasPublishedQuizQueryHandler(IGenericRepository<Diploma> diplomas)
    {
        _diplomas = diplomas;
    }

    public async Task<bool> Handle(HasPublishedQuizQuery request, CancellationToken cancellationToken)
    {
        return await _diplomas
            .Get(d => d.Id == request.DiplomaId
                   && !d.IsDeleted
                   && d.Quizzes.Any(q => !q.IsDeleted && q.Status == QuizStatus.Published))
            .AnyAsync(cancellationToken);
    }
}
