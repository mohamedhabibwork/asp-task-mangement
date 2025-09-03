using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskApplication.Core.Interfaces;
using TaskApplication.Infrastructure.Data;
using TaskApplication.Infrastructure.Repositories;
using TaskApplication.Infrastructure.Services;

namespace TaskApplication.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Add DbContext
        services.AddDbContext<ApplicationDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            options.UseSqlServer(connectionString, b => b.MigrationsAssembly("TaskApplication.Infrastructure"));
        });

        // Register repositories
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));

        // Register services
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IIdempotencyService, IdempotencyService>();

        // Add Memory Cache for Idempotency
        services.AddMemoryCache();

        return services;
    }
}
