using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MikeyFriedChicken.WebAPI.FireForgetRepository.Database;

/// <summary>
/// Handles fire-and-forget database operations by creating a new scope
/// and executing work on a background thread.
/// </summary>
public class FireForgetRepositoryHandler : IFireForgetRepositoryHandler
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<FireForgetRepositoryHandler> _logger;
    private readonly IHostApplicationLifetime _applicationLifetime;

    public FireForgetRepositoryHandler(
        IServiceScopeFactory serviceScopeFactory,
        ILogger<FireForgetRepositoryHandler> logger,
        IHostApplicationLifetime applicationLifetime)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
        _applicationLifetime = applicationLifetime;
    }

    public void Execute(Func<IRepository, CancellationToken, Task> databaseWork)
    {
        // Use the application stopping token to allow graceful shutdown
        var cancellationToken = _applicationLifetime.ApplicationStopping;

        // Fire off the task, but don't await the result
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var repository = scope.ServiceProvider.GetRequiredService<IRepository>();
                await databaseWork(repository, cancellationToken);
                _logger.LogDebug("Fire-and-forget database operation completed successfully");
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Fire-and-forget operation was cancelled due to application shutdown");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error executing fire-and-forget database operation");
            }
        }, cancellationToken);
    }
}
