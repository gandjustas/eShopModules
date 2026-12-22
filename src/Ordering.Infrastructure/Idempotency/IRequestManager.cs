namespace eShop.Ordering.Infrastructure.Idempotency;

public interface IRequestManager
{
    Task<bool> ExistAsync(Guid id);

    /// <summary>
    /// Records the request. Of the callers that bring the same id at the same time exactly one gets true,
    /// the others wait for its transaction and get false, nothing is thrown.
    /// </summary>
    Task<bool> TryCreateRequestForCommandAsync<T>(Guid id);
}
