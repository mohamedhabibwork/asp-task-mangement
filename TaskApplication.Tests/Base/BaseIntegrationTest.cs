using Microsoft.Extensions.DependencyInjection;
using TaskApplication.Infrastructure.Data;

namespace TaskApplication.Tests.Base;

public class BaseIntegrationTest : IDisposable
{
    protected readonly TestWebApplicationFactory Factory;
    protected readonly HttpClient Client;
    protected readonly ApplicationDbContext DbContext;

    public BaseIntegrationTest()
    {
        Factory = new TestWebApplicationFactory();
        Client = Factory.CreateClient();
        
        // Get DbContext for test data setup
        var scope = Factory.Services.CreateScope();
        DbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        
        // Initialize database
        Factory.SeedDatabaseAsync().GetAwaiter().GetResult();
    }

    protected async Task SeedDatabaseAsync()
    {
        // Add any common test data here
        await DbContext.SaveChangesAsync();
    }

    protected async Task CleanDatabaseAsync()
    {
        await Factory.CleanDatabaseAsync();
    }

    public void Dispose()
    {
        Client?.Dispose();
        Factory?.Dispose();
    }
}
