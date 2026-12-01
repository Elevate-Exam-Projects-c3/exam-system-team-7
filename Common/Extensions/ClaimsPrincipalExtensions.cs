using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace exam_system.Common.Extensions;

// Reads the authenticated ApplicationUser.Id from the JWT claims.
public static class ClaimsPrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.TryParse(raw, out var userId) ? userId : null;
    }
}
