namespace TaskApplication.Core.Interfaces;

public interface IIdempotencyService
{
    Task<bool> IsOperationProcessedAsync(string idempotencyKey, CancellationToken cancellationToken = default);
    Task<TResult?> GetCachedResultAsync<TResult>(string idempotencyKey, CancellationToken cancellationToken = default) where TResult : class;
    Task StoreResultAsync<TResult>(string idempotencyKey, TResult result, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where TResult : class?;
    Task MarkAsProcessingAsync(string idempotencyKey, CancellationToken cancellationToken = default);
    Task<bool> IsProcessingAsync(string idempotencyKey, CancellationToken cancellationToken = default);
    Task CleanupExpiredOperationsAsync(CancellationToken cancellationToken = default);
}
