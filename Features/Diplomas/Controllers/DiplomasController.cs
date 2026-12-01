using exam_system.Common.Enums;
using exam_system.Dtos.Diploma.CreateDiploma;
using exam_system.Dtos.Diploma.GetDiploma;
using exam_system.Dtos.Diploma.UpdateDiploma;
using exam_system.Features.Diplomas.AdminCreateDiploma.Commands;
using exam_system.Features.Diplomas.AdminDeleteDiploma.Orchestrators;
using exam_system.Features.Diplomas.AdminUpdateDiploma.Commands;
using exam_system.Features.Diplomas.GetDiplomaDetail.Queries;
using exam_system.Features.Shared;
using exam_system.ViewModels.Diplomas.Mappers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace exam_system.Features.Diplomas.Controllers
{
    [ApiController]
    [Route("api/admin/diplomas")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public class DiplomasController : ControllerBase
    {
        private readonly IMediator _mediator;

        public DiplomasController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateDiplomaVM request, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(
                new CreateDiplomaCommand(request.ToDto()),
                cancellationToken);

            var response = EndpointResponse<bool>.FromResult(result);
            return StatusCode(response.StatusCode, response);
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateDiplomaVM request, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(
                new UpdateDiplomaCommand(id, request.ToDto()),
                cancellationToken);

            var response = EndpointResponse<bool>.FromResult(result);
            return StatusCode(response.StatusCode, response);
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new DeleteDiplomaOrchestrator(id), cancellationToken);

            var response = EndpointResponse<bool>.FromResult(result);
            return StatusCode(response.StatusCode, response);
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetDiplomaByIdQuery(id), cancellationToken);

            var response = EndpointResponse<GetDiplomaByIdResponse>.FromResult(result);
            return StatusCode(response.StatusCode, response);
        }
    }
}
