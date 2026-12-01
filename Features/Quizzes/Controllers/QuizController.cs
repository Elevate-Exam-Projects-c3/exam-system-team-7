using exam_system.Common.Enums;
using exam_system.Dtos.Quizes;
using exam_system.Features.Quizzes.AdminCreateQuiz.Orchestrators;
using exam_system.Features.Quizzes.AdminDeleteQuiz.Commands;
using exam_system.Features.Quizzes.AdminPublishQuiz.Orchestrators;
using exam_system.Features.Quizzes.AdminQuizPublishCheck.Orchestrators;
using exam_system.Features.Quizzes.AdminUnpublishQuiz.Orchestrators;
using exam_system.Features.Quizzes.AdminUpdateQuiz.Commands;
using exam_system.Features.Shared;
using exam_system.ViewModels.Quizes;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace exam_system.Features.Quizzes.Controllers
{
    [ApiController]
    [Route("api/admin/quizzes")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public class QuizController : ControllerBase
    {
        private readonly IMediator _mediator;

        public QuizController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost]
        public async Task<ActionResult<EndpointResponse<Guid>>> CreateQuiz(
            [FromBody] CreateQuizViewModel createQuiz,
            CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(
                new CreateQuizOrchestrator(
                    createQuiz.DiplomaId,
                    createQuiz.Title,
                    createQuiz.Instructions,
                    createQuiz.DurationMinutes,
                    createQuiz.PassScore,
                    createQuiz.MaxAttempts,
                    createQuiz.StartDate,
                    createQuiz.EndDate),
                cancellationToken);

            return StatusCode(result.StatusCode, EndpointResponse<Guid>.FromResult(result));
        }

        [HttpPut("{quizId:guid}")]
        public async Task<ActionResult<EndpointResponse<Guid>>> UpdateQuiz(
            Guid quizId,
            [FromBody] UpdateQuizViewModel updateQuiz,
            CancellationToken cancellationToken)
        {
            var command = new UpdateQuizCommand(
                quizId,
                updateQuiz.Title,
                updateQuiz.Instructions,
                updateQuiz.DurationMinutes,
                updateQuiz.PassScore,
                updateQuiz.MaxAttempts,
                updateQuiz.StartDate,
                updateQuiz.EndDate);

            var result = await _mediator.Send(command, cancellationToken);
            return StatusCode(result.StatusCode, EndpointResponse<Guid>.FromResult(result));
        }

        [HttpDelete("{quizId:guid}")]
        public async Task<ActionResult<EndpointResponse<bool>>> DeleteQuiz(Guid quizId, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new DeleteQuizCommand(quizId), cancellationToken);
            return StatusCode(result.StatusCode, EndpointResponse<bool>.FromResult(result));
        }

        [HttpGet("{quizId:guid}/publish-check")]
        public async Task<ActionResult<EndpointResponse<QuizPublishCheckDto>>> GetPublishCheck(Guid quizId, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new QuizPublishCheckListOrchestrator(quizId), cancellationToken);
            return StatusCode(result.StatusCode, EndpointResponse<QuizPublishCheckDto>.FromResult(result));
        }

        [HttpPatch("{quizId:guid}/publish")]
        public async Task<ActionResult<EndpointResponse<Guid>>> PublishQuiz(Guid quizId, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new AdminPublishQuizOrchestrator(quizId), cancellationToken);
            return StatusCode(result.StatusCode, EndpointResponse<Guid>.FromResult(result));
        }

        [HttpPatch("{quizId:guid}/unpublish")]
        public async Task<ActionResult<EndpointResponse<Guid>>> UnpublishQuiz(Guid quizId, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new AdminUnpublishQuizOrchestrator(quizId), cancellationToken);
            return StatusCode(result.StatusCode, EndpointResponse<Guid>.FromResult(result));
        }
    }
}
