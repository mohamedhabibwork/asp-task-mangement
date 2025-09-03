using TaskApplication.Core.Entities;

namespace TaskApplication.Core.Interfaces;

public interface IUnitOfWork : IDisposable
{
    ITaskRepository Tasks { get; }
    IRepository<ApplicationUser> Users { get; }
    IRepository<RefreshToken> RefreshTokens { get; }
    IRepository<TaskAuditLog> TaskAuditLogs { get; }
    IRepository<OperationLog> OperationLogs { get; }
    
    IRepository<T> Repository<T>() where T : class;
    
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
