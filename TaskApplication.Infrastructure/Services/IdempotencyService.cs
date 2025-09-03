using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using TaskApplication.Core.Interfaces;
using TaskApplication.Core.Models;

namespace TaskApplication.Infrastructure.Services;

public class IdempotencyService : IIdempotencyService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _defaultExpiration = TimeSpan.FromHours(24);

    public IdempotencyService(IUnitOfWork unitOfWork, IMemoryCache cache)
    {
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    public async Task<bool> IsOperationProcessedAsync(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        // First check cache for faster response
        var cacheKey = $"idempotency_processed_{idempotencyKey}";
        if (_cache.TryGetValue(cacheKey, out bool isProcessed))
        {
            return isProcessed;
        }

        // Check database
        var operation = await _unitOfWork.Repository<IdempotencyOperation>()
            .FirstOrDefaultAsync(op => op.IdempotencyKey == idempotencyKey && op.IsCompleted, cancellationToken);

        var result = operation != null;
        
        // Cache the result for 5 minutes
        _cache.Set(cacheKey, result, TimeSpan.FromMinutes(5));
        
        return result;
    }

    public async Task<TResult?> GetCachedResultAsync<TResult>(string idempotencyKey, CancellationToken cancellationToken = default) where TResult : class
    {
        // First check memory cache
        var cacheKey = $"idempotency_result_{idempotencyKey}";
        if (_cache.TryGetValue(cacheKey, out TResult? cachedResult))
        {
            return cachedResult;
        }

        // Check database
        var operation = await _unitOfWork.Repository<IdempotencyOperation>()
            .FirstOrDefaultAsync(op => op.IdempotencyKey == idempotencyKey && op.IsCompleted && op.ResponseData != null, cancellationToken);

        if (operation?.ResponseData != null)
        {
            try
            {
                var result = JsonSerializer.Deserialize<TResult>(operation.ResponseData);
                
                // Cache the result
                _cache.Set(cacheKey, result, TimeSpan.FromMinutes(15));
                
                return result;
            }
            catch (JsonException)
            {
                // If deserialization fails, return null
                return null;
            }
        }

        return null;
    }

    public async Task StoreResultAsync<TResult>(string idempotencyKey, TResult result, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where TResult : class
    {
        var expirationTime = expiration ?? _defaultExpiration;
        var serializedResult = JsonSerializer.Serialize(result);

        // Update or create the operation record
        var operation = await _unitOfWork.Repository<IdempotencyOperation>()
            .FirstOrDefaultAsync(op => op.IdempotencyKey == idempotencyKey, cancellationToken);

        if (operation != null)
        {
            operation.ResponseData = serializedResult;
            operation.IsCompleted = true;
            operation.IsProcessing = false;
            operation.CompletedAt = DateTime.UtcNow;
            operation.ExpiresAt = DateTime.UtcNow.Add(expirationTime);
            
            await _unitOfWork.Repository<IdempotencyOperation>().UpdateAsync(operation, cancellationToken);
        }
        else
        {
            operation = new IdempotencyOperation
            {
                IdempotencyKey = idempotencyKey,
                ResponseData = serializedResult,
                IsCompleted = true,
                IsProcessing = false,
                CompletedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.Add(expirationTime)
            };
            
            await _unitOfWork.Repository<IdempotencyOperation>().AddAsync(operation, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Cache the result in memory
        var cacheKey = $"idempotency_result_{idempotencyKey}";
        _cache.Set(cacheKey, result, TimeSpan.FromMinutes(15));
        
        // Mark as processed in cache
        var processedCacheKey = $"idempotency_processed_{idempotencyKey}";
        _cache.Set(processedCacheKey, true, TimeSpan.FromMinutes(5));
    }

    public async Task MarkAsProcessingAsync(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        var operation = await _unitOfWork.Repository<IdempotencyOperation>()
            .FirstOrDefaultAsync(op => op.IdempotencyKey == idempotencyKey, cancellationToken);

        if (operation != null)
        {
            operation.IsProcessing = true;
            await _unitOfWork.Repository<IdempotencyOperation>().UpdateAsync(operation, cancellationToken);
        }
        else
        {
            operation = new IdempotencyOperation
            {
                IdempotencyKey = idempotencyKey,
                IsProcessing = true
            };
            
            await _unitOfWork.Repository<IdempotencyOperation>().AddAsync(operation, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Cache processing state
        var cacheKey = $"idempotency_processing_{idempotencyKey}";
        _cache.Set(cacheKey, true, TimeSpan.FromMinutes(5));
    }

    public async Task<bool> IsProcessingAsync(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        // Check cache first
        var cacheKey = $"idempotency_processing_{idempotencyKey}";
        if (_cache.TryGetValue(cacheKey, out bool isProcessing))
        {
            return isProcessing;
        }

        // Check database
        var operation = await _unitOfWork.Repository<IdempotencyOperation>()
            .FirstOrDefaultAsync(op => op.IdempotencyKey == idempotencyKey && op.IsProcessing, cancellationToken);

        var result = operation != null;
        
        // Cache the result
        _cache.Set(cacheKey, result, TimeSpan.FromMinutes(2));
        
        return result;
    }

    public async Task CleanupExpiredOperationsAsync(CancellationToken cancellationToken = default)
    {
        var expiredOperations = await _unitOfWork.Repository<IdempotencyOperation>()
            .FindAsync(op => op.ExpiresAt <= DateTime.UtcNow, cancellationToken);

        if (expiredOperations.Any())
        {
            await _unitOfWork.Repository<IdempotencyOperation>().DeleteRangeAsync(expiredOperations, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
