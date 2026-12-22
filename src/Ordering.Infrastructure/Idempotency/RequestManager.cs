namespace eShop.Ordering.Infrastructure.Idempotency;

public class RequestManager : IRequestManager
{
    private readonly DbContext _context;

    public RequestManager(DbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }


    public Task<bool> ExistAsync(Guid id)
        => _context.Set<ClientRequest>().AsNoTracking().AnyAsync(request => request.Id == id);

    // The primary key decides who was first: the second insert waits for the transaction of the first, and when it
    // commits there is nothing to insert. A unique violation would abort the transaction of the loser, this does not
    public async Task<bool> TryCreateRequestForCommandAsync<T>(Guid id)
    {
        var inserted = await _context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO ordering.requests ("Id", "Name", "Time")
            VALUES ({id}, {typeof(T).Name}, {DateTime.UtcNow})
            ON CONFLICT ("Id") DO NOTHING
            """);

        return inserted == 1;
    }
}
