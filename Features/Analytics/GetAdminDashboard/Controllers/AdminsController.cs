using exam_system.Common.Enums;
using exam_system.Features.Analytics.GetAdminDashboard.Queries;
using exam_system.Features.Shared;
using exam_system.ViewModels.Admin;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace exam_system.Features.Analytics.GetAdminDashboard.Controllers
{
    // EXAM-25: Admin Dashboard snapshot (5-minute server-side cache).
    [Route("api/admin/dashboard")]
    [ApiController]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public class AdminsController(IMediator mediator) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<EndpointResponse<AdminDashboardViewModel>>> GetDashboard(CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new AdminDashboardOrchestrator(), cancellationToken);

            var adminDashBoardViewModel = new AdminDashboardViewModel
            {
                AveragePassRate = result.AveragePassRate,
                TotalActiveUsers = result.TotalActiveUsers,
                TotalAttembts = result.TotalAttembts,
                TotalNumberOfDiplomas = result.TotalNumberOfDiplomas,
                TotalNumberOfQuizes = result.TotalNumberOfQuizes,
                TotalRegistredUsers = result.TotalRegistredUsers
            };

            return Ok(EndpointResponse<AdminDashboardViewModel>.FromResult(
                RequestResponse<AdminDashboardViewModel>.Ok(adminDashBoardViewModel, "Admin dashboard retrieved successfully.")));
        }
    }
}
