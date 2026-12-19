
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CoffeeShopTestDb.Services.Business
{
    public class ReservationExpiryWorker
        : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;

        private readonly ILogger<ReservationExpiryWorker>
            _logger;

        public ReservationExpiryWorker(
            IServiceScopeFactory scopeFactory,
            ILogger<ReservationExpiryWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await using var scope =
                        _scopeFactory.CreateAsyncScope();

                    var service = scope.ServiceProvider
                        .GetRequiredService<CashierOrderService>();

                    int expiredCount =
                        await service.ExpirePendingOrdersAsync();

                    if (expiredCount > 0)
                    {
                        _logger.LogInformation(
                            "Expired {Count} pending orders.",
                            expiredCount);
                    }
                }
                catch (Exception ex)
                    when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogError(
                        ex,
                        "Reservation expiration check failed.");
                }

                try
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(15),
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}
