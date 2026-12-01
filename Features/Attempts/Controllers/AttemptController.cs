using exam_system.Common.Enums;
using exam_system.Common.Extensions;
using exam_system.Dtos.Attempts;
using exam_system.Dtos.Quizes;
using exam_system.Features.Attempts.CheckRemainingTime.Orchestrators;
using exam_system.Features.Attempts.GetAttemptHistory.Orchestrators;
using exam_system.Features.Attempts.GetAttemptResults.Orchestrators;
using exam_system.Features.Attempts.StartAttempt.Orchestrators;
using exam_system.Features.Attempts.SubmitAttempt.Orchestrators;
using exam_system.Features.Attempts.SubmitQuestionAnswer.Orchestrators;
using exam_system.Features.Shared;
using exam_system.ViewModels.Attempts;
using exam_system.ViewModels.Options;
using exam_system.ViewModels.Questions;
using exam_system.ViewModels.Quizes;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace exam_system.Features.Attempts.Controllers
{
    [ApiController]
    [Authorize(Roles = nameof(UserRole.Student))]
    public class AttemptController : ControllerBase
    {
        private readonly IMediator _mediator;

        public AttemptController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // POST /api/quizzes/{quizId}/attempts — EXAM-19 Start Quiz Attempt
        [HttpPost("api/quizzes/{quizId:guid}/attempts")]
        public async Task<ActionResult<EndpointResponse<StartQuizViewModel>>> StartQuiz(Guid quizId, CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue)
                return Unauthorized();

            var result = await _mediator.Send(new StartQuizOrchestrator(userId.Value, quizId), cancellationToken);

            if (!result.Success || result.Data == null)
            {
                return StatusCode(result.StatusCode, EndpointResponse<StartQuizViewModel>
                    .FromResult(RequestResponse<StartQuizViewModel>.Fail(result.Message, result.StatusCode)));
            }

            var viewModel = new StartQuizViewModel
            {
                AttemptId = result.Data.AttemptId,
                StartTime = result.Data.StartTime!.Value,
                Deadline = result.Data.Deadline,
                Questions = result.Data.Questions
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
                    .ToList()
            };

            return StatusCode(result.StatusCode, EndpointResponse<StartQuizViewModel>
                .FromResult(RequestResponse<StartQuizViewModel>.Ok(viewModel, result.Message)));
        }

        // GET /api/attempts/{attemptId}/time-remaining — EXAM-21 Check Remaining Time
        [HttpGet("api/attempts/{attemptId:guid}/time-remaining")]
        public async Task<ActionResult<EndpointResponse<AttemptTimeRemainingDto>>> GetTimeRemaining(Guid attemptId, CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue)
                return Unauthorized();

            var result = await _mediator.Send(new GetAttemptTimeRemainingOrchestrator(attemptId, userId.Value), cancellationToken);

            return StatusCode(result.StatusCode, EndpointResponse<AttemptTimeRemainingDto>.FromResult(result));
        }

        // POST /api/attempts/{attemptId}/answers — EXAM-20 Answer a Question (UPSERT + Deadline Guard)
        [HttpPost("api/attempts/{attemptId:guid}/answers")]
        public async Task<ActionResult<EndpointResponse<AnswerSavedViewModel>>> AnswerQuestion(
            Guid attemptId,
            [FromBody] SubmitQuestionAnswerRequestViewModel request,
            CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue)
                return Unauthorized();

            var result = await _mediator.Send(
                new SubmitQuestionAnswerCommand(
                    attemptId,
                    userId.Value,
                    request.QuestionId,
                    request.SelectedOptionId),
                cancellationToken);

            if (!result.Success || result.Data is null)
            {
                return StatusCode(
                    result.StatusCode,
                    EndpointResponse<AnswerSavedViewModel>.FromResult(
                        RequestResponse<AnswerSavedViewModel>.Fail(result.Message, result.StatusCode, result.Errors)));
            }

            var viewModel = new AnswerSavedViewModel
            {
                AnswerId = result.Data.AnswerId,
                AttemptId = result.Data.AttemptId,
                QuestionId = result.Data.QuestionId,
                SelectedOptionId = result.Data.SelectedOptionId,
                AnsweredAt = result.Data.AnsweredAt
            };

            return StatusCode(
                result.StatusCode,
                EndpointResponse<AnswerSavedViewModel>.FromResult(
                    RequestResponse<AnswerSavedViewModel>.Ok(viewModel, result.Message)));
        }

        // POST /api/attempts/{attemptId}/submit — EXAM-22 Submit Quiz Attempt & Score
        [HttpPost("api/attempts/{attemptId:guid}/submit")]
        public async Task<ActionResult<EndpointResponse<SubmitAttemptViewModel>>> SubmitAttempt(Guid attemptId, CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue)
                return Unauthorized();

            var result = await _mediator.Send(new SubmitAttemptCommand(attemptId, userId.Value), cancellationToken);

            if (!result.Success || result.Data is null)
            {
                return StatusCode(
                    result.StatusCode,
                    EndpointResponse<SubmitAttemptViewModel>.FromResult(
                        RequestResponse<SubmitAttemptViewModel>.Fail(result.Message, result.StatusCode, result.Errors)));
            }

            var viewModel = new SubmitAttemptViewModel
            {
                AttemptId = result.Data.AttemptId,
                QuizId = result.Data.QuizId,
                Status = result.Data.Status.ToString(),
                Score = result.Data.Score,
                PassScore = result.Data.PassScore,
                Passed = result.Data.Passed,
                CorrectAnswers = result.Data.CorrectAnswers,
                TotalQuestions = result.Data.TotalQuestions,
                SubmittedAt = result.Data.SubmittedAt
            };

            return StatusCode(
                result.StatusCode,
                EndpointResponse<SubmitAttemptViewModel>.FromResult(
                    RequestResponse<SubmitAttemptViewModel>.Ok(viewModel, result.Message)));
        }

        // GET /api/attempts/{attemptId}/results — EXAM-23 View Attempt Results
        [HttpGet("api/attempts/{attemptId:guid}/results")]
        public async Task<ActionResult<EndpointResponse<AttemptResultsViewModel>>> GetAttemptResults(Guid attemptId, CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue)
                return Unauthorized();

            var result = await _mediator.Send(new GetAttemptResultsOrchestrator(attemptId, userId.Value), cancellationToken);

            if (!result.Success || result.Data is null)
            {
                return StatusCode(
                    result.StatusCode,
                    EndpointResponse<AttemptResultsViewModel>.FromResult(
                        RequestResponse<AttemptResultsViewModel>.Fail(result.Message, result.StatusCode, result.Errors)));
            }

            var viewModel = new AttemptResultsViewModel
            {
                AttemptId = result.Data.AttemptId,
                QuizId = result.Data.QuizId,
                QuizTitle = result.Data.QuizTitle,
                Status = result.Data.Status,
                Score = result.Data.Score,
                PassScore = result.Data.PassScore,
                Passed = result.Data.Passed,
                StartedAt = result.Data.StartedAt,
                SubmittedAt = result.Data.SubmittedAt,
                Questions = result.Data.Questions.Select(q => new QuestionResultItemViewModel
                {
                    QuestionId = q.QuestionId,
                    QuestionText = q.QuestionText,
                    SelectedOptionId = q.SelectedOptionId,
                    SelectedOptionText = q.SelectedOptionText,
                    IsCorrect = q.IsCorrect,
                    CorrectOptionId = q.CorrectOptionId,
                    CorrectOptionText = q.CorrectOptionText,
                    Explanation = q.Explanation
                }).ToList()
            };

            return StatusCode(
                result.StatusCode,
                EndpointResponse<AttemptResultsViewModel>.FromResult(
                    RequestResponse<AttemptResultsViewModel>.Ok(viewModel, result.Message)));
        }

        // GET /api/students/me/attempts — EXAM-24 My Attempt History
        [HttpGet("api/students/me/attempts")]
        public async Task<ActionResult<EndpointResponse<PaginatedResult<AttemptHistoryRecordsDto>>>> GetAttemptHistory(
            [FromQuery] int pageIndex = 1,
            [FromQuery] int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            var userId = User.GetUserId();
            if (!userId.HasValue)
                return Unauthorized();

            var result = await _mediator.Send(
                new GetAttemptHistoryOrchestrator(userId.Value, pageIndex, pageSize),
                cancellationToken);

            return StatusCode(result.StatusCode, EndpointResponse<PaginatedResult<AttemptHistoryRecordsDto>>.FromResult(result));
        }
    }
}
