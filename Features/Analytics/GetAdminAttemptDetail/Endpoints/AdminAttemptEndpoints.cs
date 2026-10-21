using exam_system.Common.Enums;
using exam_system.Features.Analytics.GetAdminAttemptDetail.Queries;
using exam_system.Dtos.Attempts;
using exam_system.Features.Shared;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Runtime.CompilerServices;

namespace exam_system.Features.Analytics.GetAdminAttemptDetail.Endpoints
{
    public static class AdminAttemptEndpoints
    {
        public static IEndpointRouteBuilder MapAdminAttemptEndpoints(this IEndpointRouteBuilder app)
        {
            app.MapGet("/api/admin/attempts/{attemptId:guid}", GetAttemptDetail)
                .WithName("GetAdminAttemptDetail")
                .WithTags("AdminAttempt")
                .RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.Admin)))
                .Produces<EndpointResponse<AttemptDetailDto>>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status401Unauthorized)
                .Produces(StatusCodes.Status403Forbidden);

            return app;
        }

        private static async Task<Ok<EndpointResponse<AttemptDetailDto>>> GetAttemptDetail
            (Guid attemptId, IMediator mediator, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetAdminAttemptDetailQuery(attemptId), cancellationToken);
            return TypedResults.Ok(EndpointResponse<AttemptDetailDto>.FromResult(result));
        }
    }
}
