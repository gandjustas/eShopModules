using eShop.Contracts.Ordering;
using Microsoft.Extensions.Options;

namespace eShop.OrderProcessor.Services
{
    internal class GracePeriodManagerService(
        IOptions<BackgroundTaskOptions> options,
        IOrderingService ordering,
        ILogger<GracePeriodManagerService> logger) : BackgroundService
    {
        private readonly BackgroundTaskOptions _options = options?.Value ?? throw new ArgumentNullException(nameof(options));

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var delayTime = TimeSpan.FromSeconds(_options.CheckUpdateTime);

            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("GracePeriodManagerService is starting.");
                stoppingToken.Register(() => logger.LogDebug("GracePeriodManagerService background task is stopping."));
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                if (logger.IsEnabled(LogLevel.Debug))
                {
                    logger.LogDebug("GracePeriodManagerService background task is doing background work.");
                }

                await CheckConfirmedGracePeriodOrders(stoppingToken);

                await Task.Delay(delayTime, stoppingToken);
            }

            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("GracePeriodManagerService background task is stopping.");
            }
        }

        internal async Task CheckConfirmedGracePeriodOrders(CancellationToken cancellationToken = default)
        {
            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("Checking confirmed grace period orders");
            }

            IReadOnlyList<int> orderIds;
            try
            {
                orderIds = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.FromMinutes(_options.GracePeriodTime));
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "The orders after the grace period could not be looked up");
                return;
            }

            foreach (var orderId in orderIds)
            {
                // The order is paid, or cancelled, in one transaction. When it fails the order stays as it was
                // and the next look finds it again
                try
                {
                    await ordering.StartFulfilmentAsync(orderId);
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    logger.LogError(ex, "The order {OrderId} could not be fulfilled, the next look will try again", orderId);
                }
            }
        }

    }
}
