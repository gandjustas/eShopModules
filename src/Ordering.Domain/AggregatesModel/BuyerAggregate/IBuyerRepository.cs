namespace eShop.Ordering.Domain.AggregatesModel.BuyerAggregate;

//This is just the RepositoryContracts or Interface defined at the Domain Layer
//as requisite for the Buyer Aggregate

public interface IBuyerRepository : IRepository<Buyer>
{
    Buyer Add(Buyer buyer);
    Buyer Update(Buyer buyer);
    /// <summary>
    /// Makes the other transactions that ask for the same buyer wait until the current one is over,
    /// so two first orders of a new buyer do not both decide that the buyer is missing.
    /// </summary>
    Task LockAsync(string BuyerIdentityGuid);
    Task<Buyer> FindAsync(string BuyerIdentityGuid);
    Task<Buyer> FindByIdAsync(int id);
}

