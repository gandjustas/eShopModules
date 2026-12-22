using Microsoft.Extensions.Options;

namespace Webhooks.API.Services;

internal sealed class WebhookDeliveryOptions
{
    /// <summary>How many deliveries a worker takes at once.</summary>
    public int BatchSize { get; set; } = 50;

    /// <summary>How many times a delivery is tried. When the last one fails the delivery stays failed.</summary>
    public int MaxAttempts { get; set; } = 5;

    /// <summary>How long the worker waits when there was nothing to send.</summary>
    public int PollSeconds { get; set; } = 5;

    /// <summary>The wait before the next try of a delivery, as long as this for every try that failed.</summary>
    public int RetryDelaySeconds { get; set; } = 30;

    /// <summary>How long a taken delivery is held for the worker, in case the worker dies before it writes the result.</summary>
    public int LeaseSeconds { get; set; } = 120;

    /// <summary>How long the worker waits for one client.</summary>
    public int ClientTimeoutSeconds { get; set; } = 10;
}

/// <summary>
/// Sends the queued hooks in the background. It takes a batch, groups it by the type of the hook, sends the hooks of a
/// group at once and waits for all of them, then writes what came of each. A delivery that failed is tried again later, not more
/// than MaxAttempts times. Workers that run at the same time take different deliveries.
/// </summary>
internal sealed class WebhookDeliveryService(
    IServiceScopeFactory scopes,
    IOptions<WebhookDeliveryOptions> options,
    ILogger<WebhookDeliveryService> logger) : BackgroundService
{
    private readonly WebhookDeliveryOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var delivered = 0;
            try
            {
                delivered = await DeliverBatchAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "The hooks could not be delivered, the next look will try again");
            }

            // A full batch means there may be more: do not wait
            if (delivered < _options.BatchSize)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(_options.PollSeconds), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    /// <summary>Delivers one batch and answers how many deliveries it took.</summary>
    internal async Task<int> DeliverBatchAsync(CancellationToken cancellationToken = default)
    {
        var batch = await ClaimAsync(cancellationToken);
        if (batch.Count == 0)
        {
            return 0;
        }

        var results = new List<Result>();
        foreach (var group in batch.GroupBy(delivery => delivery.Type))
        {
            results.AddRange(await Task.WhenAll(group.Select(delivery => SendAsync(delivery, cancellationToken))));
        }

        await RecordAsync(results, cancellationToken);
        return batch.Count;
    }

    // The deliveries that are due, taken for this worker: the ones another worker holds are skipped. The try counts as made
    // and the lease keeps the others away until the result is written
    private async Task<List<Claimed>> ClaimAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        var claimed = new List<Claimed>();

        await context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            claimed.Clear();
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            var now = DateTime.UtcNow;
            var size = _options.BatchSize;

            var due = await context.Deliveries
                .FromSql($"""
                    SELECT * FROM webhooks."Deliveries"
                    WHERE "Status" = 0 AND "NextAttemptAt" <= {now}
                    ORDER BY "Id"
                    LIMIT {size}
                    FOR UPDATE SKIP LOCKED
                    """)
                .ToListAsync(cancellationToken);

            foreach (var delivery in due)
            {
                delivery.Attempts++;
                delivery.NextAttemptAt = now.AddSeconds(_options.LeaseSeconds);
                claimed.Add(new Claimed(delivery.Id, delivery.Type, delivery.DestUrl, delivery.Token, delivery.Payload));
            }

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });

        return claimed;
    }

    private async Task<Result> SendAsync(Claimed delivery, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(_options.ClientTimeoutSeconds));

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var sender = scope.ServiceProvider.GetRequiredService<IWebhooksSender>();
            return await sender.SendAsync(delivery.DestUrl, delivery.Token, delivery.Payload, timeout.Token)
                ? new Result(delivery.Id, true, null)
                : new Result(delivery.Id, false, "The client did not take the hook");
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            return new Result(delivery.Id, false, ex.Message);
        }
    }

    private async Task RecordAsync(List<Result> results, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();

        await context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            var ids = results.Select(result => result.Id).ToList();
            var deliveries = await context.Deliveries.Where(delivery => ids.Contains(delivery.Id)).ToDictionaryAsync(delivery => delivery.Id, cancellationToken);
            var now = DateTime.UtcNow;

            foreach (var result in results)
            {
                var delivery = deliveries[result.Id];
                if (result.Delivered)
                {
                    delivery.Status = DeliveryStatus.Sent;
                    delivery.SentAt = now;
                    delivery.Error = null;
                }
                else
                {
                    delivery.Error = result.Error;
                    if (delivery.Attempts >= _options.MaxAttempts)
                    {
                        delivery.Status = DeliveryStatus.Failed;
                        logger.LogWarning("The hook {DeliveryId} for {DestUrl} failed {Attempts} times and is given up: {Error}", delivery.Id, delivery.DestUrl, delivery.Attempts, result.Error);
                    }
                    else
                    {
                        // Later for every try that failed, so a client that is down is not asked all the time
                        delivery.NextAttemptAt = now.AddSeconds(_options.RetryDelaySeconds * delivery.Attempts);
                    }
                }
            }

            await context.SaveChangesAsync(cancellationToken);
        });
    }

    private sealed record Claimed(long Id, WebhookType Type, string DestUrl, string Token, string Payload);

    private sealed record Result(long Id, bool Delivered, string Error);
}
