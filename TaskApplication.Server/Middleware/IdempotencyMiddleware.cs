using System.Text;
using System.Text.Json;
using TaskApplication.Core.Interfaces;
using TaskApplication.Server.DTOs.Common;

namespace TaskApplication.Server.Middleware;

public class IdempotencyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<IdempotencyMiddleware> _logger;

    public IdempotencyMiddleware(RequestDelegate next, ILogger<IdempotencyMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IIdempotencyService idempotencyService)
    {
        // Only apply idempotency to POST, PUT, PATCH methods
        if (!IsIdempotentMethod(context.Request.Method))
        {
            await _next(context);
            return;
        }

        // Check for idempotency key in headers
        var idempotencyKey = context.Request.Headers["Idempotency-Key"].FirstOrDefault();
        
        if (string.IsNullOrEmpty(idempotencyKey))
        {
            await _next(context);
            return;
        }

        try
        {
            // Check if operation is already being processed
            if (await idempotencyService.IsProcessingAsync(idempotencyKey))
            {
                context.Response.StatusCode = 409; // Conflict
                await context.Response.WriteAsync("Operation is currently being processed");
                return;
            }

            // Check if operation was already completed
            if (await idempotencyService.IsOperationProcessedAsync(idempotencyKey))
            {
                var cachedResult = await idempotencyService.GetCachedResultAsync<object>(idempotencyKey);
                if (cachedResult != null)
                {
                    context.Response.StatusCode = 200;
                    context.Response.ContentType = "application/json";
                    
                    var json = JsonSerializer.Serialize(cachedResult);
                    await context.Response.WriteAsync(json);
                    return;
                }
            }

            // Mark as processing
            await idempotencyService.MarkAsProcessingAsync(idempotencyKey);

            // Capture the response
            var originalBodyStream = context.Response.Body;
            using var responseBody = new MemoryStream();
            context.Response.Body = responseBody;

            await _next(context);

            // If the response was successful, cache it
            if (context.Response.StatusCode >= 200 && context.Response.StatusCode < 300)
            {
                responseBody.Seek(0, SeekOrigin.Begin);
                var responseText = await new StreamReader(responseBody).ReadToEndAsync();
                
                if (!string.IsNullOrEmpty(responseText))
                {
                    try
                    {
                        var responseObject = JsonSerializer.Deserialize<object>(responseText);
                        await idempotencyService.StoreResultAsync(idempotencyKey, responseObject);
                    }
                    catch (JsonException ex)
                    {
                        _logger.LogWarning(ex, "Failed to deserialize response for idempotency key {IdempotencyKey}", idempotencyKey);
                    }
                }
            }

            // Copy the response back to the original stream
            responseBody.Seek(0, SeekOrigin.Begin);
            await responseBody.CopyToAsync(originalBodyStream);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing idempotency for key {IdempotencyKey}", idempotencyKey);
            await _next(context);
        }
    }

    private static bool IsIdempotentMethod(string method)
    {
        return method.Equals("POST", StringComparison.OrdinalIgnoreCase) ||
               method.Equals("PUT", StringComparison.OrdinalIgnoreCase) ||
               method.Equals("PATCH", StringComparison.OrdinalIgnoreCase);
    }
}
