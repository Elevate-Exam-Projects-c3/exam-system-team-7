using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace exam_system.Tests;

// EXAM-115: calls every protected endpoint with Admin and Student tokens
// and asserts the expected 200/403 outcome for each.
[Collection(IntegrationTestCollection.Name)]
public class AuthorizationTests
{
    private readonly IntegrationTestFixture _fixture;

    public AuthorizationTests(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
    }

    // Every protected endpoint with the outcome expected from each role.
    // Admin-only endpoints: Admin -> allowed (any non-401/403 status), Student -> 403. Student-only: the reverse.
    public static TheoryData<string, HttpMethod, string?, HttpStatusCode, HttpStatusCode> ProtectedEndpoints => new()
    {
        // { url, method, body, admin outcome, student outcome }
        // POST with an empty body passes authorization (Admin) then fails validation -> 400, not 403.
        { "/api/admin/diplomas", HttpMethod.Post, "{}", HttpStatusCode.BadRequest, HttpStatusCode.Forbidden },
        { "/api/admin/quizzes/01111111-1111-1111-1111-111111111111/publish-check", HttpMethod.Get, null, HttpStatusCode.OK, HttpStatusCode.Forbidden },
        { "/api/diplomas", HttpMethod.Get, null, HttpStatusCode.Forbidden, HttpStatusCode.OK },
        { "/api/diplomas/d1111111-1111-1111-1111-111111111111", HttpMethod.Get, null, HttpStatusCode.Forbidden, HttpStatusCode.OK },
        { "/api/diplomas/d3333333-3333-3333-3333-333333333333", HttpMethod.Get, null, HttpStatusCode.Forbidden, HttpStatusCode.NotFound },
        { "/api/admin/dashboard", HttpMethod.Get, null, HttpStatusCode.OK, HttpStatusCode.Forbidden },
        { "/api/students/me/dashboard", HttpMethod.Get, null, HttpStatusCode.Forbidden, HttpStatusCode.OK },
        { "/api/admin/questions/01111111-1111-1111-1111-111111111111", HttpMethod.Get, null, HttpStatusCode.OK, HttpStatusCode.Forbidden },
        { "/api/attempts/01111111-aaaa-1111-1111-111111111111/time-remaining", HttpMethod.Get, null, HttpStatusCode.Forbidden, HttpStatusCode.OK },
        { "/api/attempts/02222222-bbbb-2222-2222-222222222222/time-remaining", HttpMethod.Get, null, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden },
        { "/api/attempts/01111111-aaaa-1111-1111-111111111111/answers", HttpMethod.Post, "{\"questionId\":\"aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa\"}", HttpStatusCode.Forbidden, HttpStatusCode.Conflict },
        { "/api/attempts/01111111-aaaa-1111-1111-111111111111/submit", HttpMethod.Post, null, HttpStatusCode.Forbidden, HttpStatusCode.Conflict },
        { "/api/attempts/01111111-aaaa-1111-1111-111111111111/results", HttpMethod.Get, null, HttpStatusCode.Forbidden, HttpStatusCode.OK },
        { "/api/attempts/02222222-bbbb-2222-2222-222222222222/results", HttpMethod.Get, null, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden },
        { "/api/students/me/attempts", HttpMethod.Get, null, HttpStatusCode.Forbidden, HttpStatusCode.OK },
    };

    [Theory]
    [MemberData(nameof(ProtectedEndpoints))]
    public async Task ProtectedEndpoint_ReturnsExpectedStatus_ForEachRole(
        string url, HttpMethod method, string? body,
        HttpStatusCode adminExpected, HttpStatusCode studentExpected)
    {
        var adminResponse = await SendAsync(_fixture.CreateClientWithToken(_fixture.AdminToken), method, url, body);
        Assert.Equal(adminExpected, adminResponse.StatusCode);

        var studentResponse = await SendAsync(_fixture.CreateClientWithToken(_fixture.JohnToken), method, url, body);
        Assert.Equal(studentExpected, studentResponse.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401()
    {
        var client = _fixture.Factory.CreateClient();
        var response = await client.GetAsync("/api/admin/dashboard");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public void Login_WithSeedAdmin_ReturnsTokenWithAdminRole()
    {
        var token = _fixture.AdminToken;

        // Validate with the SAME key the app issued the token with (read from config — single source of truth).
        var config = _fixture.Factory.Services.GetRequiredService<IConfiguration>();
        var key = config["Jwt:Key"]!;

        var principal = new System.Security.Claims.ClaimsPrincipal(
            new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler()
                .ValidateToken(token, new Microsoft.IdentityModel.Tokens.TokenValidationParameters
                {
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateLifetime = false,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
                        System.Text.Encoding.UTF8.GetBytes(key)),
                }, out _));

        Assert.Equal("Admin", principal.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value);
    }

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client, HttpMethod method, string url, string? body)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
            request.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        return await client.SendAsync(request);
    }
}
