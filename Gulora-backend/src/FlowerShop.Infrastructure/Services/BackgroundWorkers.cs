using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FlowerShop.Infrastructure.Services;

public abstract class PeriodicWorker(IServiceScopeFactory scopes, ILogger logger, TimeSpan interval) : BackgroundService
{
    protected abstract Task RunOnceAsync(IServiceProvider sp, CancellationToken ct);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(interval);
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                await RunOnceAsync(scope.ServiceProvider, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "{Worker} iteration failed", GetType().Name);
            }
            try { if (!await timer.WaitForNextTickAsync(ct)) break; }
            catch (OperationCanceledException) { break; }
        }
    }
}

public sealed class OutboxWorker(IServiceScopeFactory scopes, ILogger<OutboxWorker> logger)
    : PeriodicWorker(scopes, logger, TimeSpan.FromSeconds(5))
{
    protected override Task RunOnceAsync(IServiceProvider sp, CancellationToken ct) =>
        sp.GetRequiredService<OutboxDispatcher>().DispatchBatchAsync(ct: ct);
}

public sealed class ReservationExpiryWorker(IServiceScopeFactory scopes, ILogger<ReservationExpiryWorker> logger)
    : PeriodicWorker(scopes, logger, TimeSpan.FromMinutes(1))
{
    protected override Task RunOnceAsync(IServiceProvider sp, CancellationToken ct) =>
        sp.GetRequiredService<FlowerShop.Application.Interfaces.IInventoryService>().ExpireReservationsAsync(null, ct);
}
