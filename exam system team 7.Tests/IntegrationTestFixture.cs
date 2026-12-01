using System.Net.Http.Headers;
using System.Net.Http.Json;
using exam_system.Persistence.Context;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace exam_system.Tests;

[CollectionDefinition(Name)]
public class IntegrationTestCollection : ICollectionFixture<IntegrationTestFixture>
{
    public const string Name = "IntegrationTests";
}

// Single shared WebApplicationFactory + one-time DB provisioning & seed for all integration tests.
// Prevents parallel EnsureCreatedAsync / SeedAsync race conditions against an empty CI SQL Server
// and caches seed-account JWTs so tests never trip the 10 req/min auth rate limiter.
public class IntegrationTestFixture : IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _baseFactory = new();

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;
    public string AdminToken { get; private set; } = string.Empty;
    public string JohnToken { get; private set; } = string.Empty;
    public string SarahToken { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        Factory = _baseFactory.WithWebHostBuilder(builder =>
            builder.UseEnvironment(Microsoft.Extensions.Hosting.Environments.Development));

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();

            var logger = scope.ServiceProvider.GetRequiredService<ILogger<IntegrationTestFixture>>();
            await AppDbContextSeed.SeedAsync(db, logger);
        }

        AdminToken = await LoginAsync("admin@examsystem.com", "Admin@123456");
        JohnToken = await LoginAsync("john.doe@student.com", "Student@123456");
        SarahToken = await LoginAsync("sarah.connor@student.com", "Student@123456");
    }

    public Task DisposeAsync()
    {
        Factory.Dispose();
        _baseFactory.Dispose();
        return Task.CompletedTask;
    }

    public HttpClient CreateClientWithToken(string token)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var client = Factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return body!.Data.AccessToken;
    }

    private record LoginResponse(LoginData Data);
    private record LoginData(string AccessToken, string RefreshToken);
}
