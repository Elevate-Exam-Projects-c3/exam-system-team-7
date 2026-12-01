using exam_system.Common.Enums;
using exam_system.Dtos.Options;
using exam_system.Features.Questions.AdminCreateQuestion.Orchestrators;
using exam_system.Features.Questions.AdminDeleteQuestion.Orchestrators;
using exam_system.Features.Questions.AdminGetQuestion.Queries;
using exam_system.Features.Questions.AdminUpdateQuestion.Orchestrators;
using exam_system.Features.Shared;
using exam_system.ViewModels.Options;
using exam_system.ViewModels.Questions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace exam_system.Features.Questions.Controllers
{
    [ApiController]
    [Route("api/admin/questions")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public class QuestionsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public QuestionsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost("{quizId:guid}/questions")]
        public async Task<ActionResult<EndpointResponse<Guid>>> CreateQuestion(
            Guid quizId,
            [FromBody] CreateQuestionViewModel createQuestion,
            CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(
                new CreateQuestionsAndOptionsOrchestrator(
                    quizId,
                    createQuestion.Text,
                    createQuestion.Explanation,
                    createQuestion.OrderIndex,
                    createQuestion.Options
                        .Select(x => new CreateOptionDto
                        {
                            OptionText = x.OptionText,
                            IsCorrect = x.IsCorrect
                        })
                        .ToList()),
                cancellationToken);

            return StatusCode(result.StatusCode, EndpointResponse<Guid>.FromResult(result));
        }

        [HttpGet("{quizId:guid}")]
        public async Task<ActionResult<EndpointResponse<List<QuestionViewModel>>>> GetQuestions(
            Guid quizId,
            CancellationToken cancellationToken)
        {
            var questions = await _mediator.Send(new GetQuizQuestionsQuery(quizId), cancellationToken);

            if (!questions.Success)
            {
                return StatusCode(
                    questions.StatusCode,
                    EndpointResponse<List<QuestionViewModel>>.FromResult(
                        RequestResponse<List<QuestionViewModel>>.Fail(
                            questions.Message,
                            questions.StatusCode,
                            questions.Errors)));
            }

            var result = questions.Data!
                .Select(q => new QuestionViewModel
                {
                    Id = q.Id,
                    Text = q.Text,
                    Options = q.Options
                        .Select(o => new QuizOptionViewModel
                        {
                            Id = o.Id,
                            OptionText = o.OptionText
                        })
                        .ToList()
                })
                .ToList();

            return StatusCode(
                questions.StatusCode,
                EndpointResponse<List<QuestionViewModel>>.FromResult(
                    RequestResponse<List<QuestionViewModel>>.Ok(result, questions.Message, questions.StatusCode)));
        }

        [HttpDelete("{quizId:guid}/{questionId:guid}")]
        public async Task<ActionResult<EndpointResponse<bool>>> DeleteQuestion(
            Guid quizId,
            Guid questionId,
            CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new DeleteQuestionOrchestrator(quizId, questionId), cancellationToken);
            return StatusCode(result.StatusCode, EndpointResponse<bool>.FromResult(result));
        }

        [HttpPut("{questionId:guid}")]
        public async Task<ActionResult<EndpointResponse<bool>>> UpdateQuestion(
            Guid questionId,
            [FromBody] UpdateQuestionViewModel request,
            CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(
                new UpdateQuestionOptionsOrchestrator(
                    questionId,
                    request.Text,
                    request.Explanation,
                    request.OrderIndex,
                    request.Options),
                cancellationToken);

            return StatusCode(result.StatusCode, EndpointResponse<bool>.FromResult(result));
        }
    }
}
