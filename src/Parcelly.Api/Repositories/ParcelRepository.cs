using Microsoft.EntityFrameworkCore;
using Parcelly.Api.Data;
using Parcelly.Api.Data.Entities;
using Parcelly.Api.Domain;

namespace Parcelly.Api.Repositories;

public interface IParcelRepository
{
    Task<Parcel?> FindAsync(long id);
    Task<List<Parcel>> GetOpenParcelsForCourierAsync(int courierId);
    Task<Customer?> FindCustomerAsync(int customerId);
    Task<Courier?> FindCourierAsync(int courierId);
    Task<int> CountAttemptsAsync(long parcelId);
    Task AddAsync(Parcel parcel);
    Task SaveChangesAsync();
}

public class ParcelRepository(ParcellyDbContext db) : IParcelRepository
{
    public Task<Parcel?> FindAsync(long id) => db.Parcels.FirstOrDefaultAsync(p => p.Id == id);

    public Task<List<Parcel>> GetOpenParcelsForCourierAsync(int courierId) =>
        db.Parcels.Where(p => p.CourierId == courierId && ParcelStatuses.Open.Contains(p.Status)).ToListAsync();

    public Task<Customer?> FindCustomerAsync(int customerId) => db.Customers.FirstOrDefaultAsync(c => c.Id == customerId);

    public Task<Courier?> FindCourierAsync(int courierId) => db.Couriers.FirstOrDefaultAsync(c => c.Id == courierId);

    public Task<int> CountAttemptsAsync(long parcelId) => db.DeliveryAttempts.CountAsync(a => a.ParcelId == parcelId);

    public async Task AddAsync(Parcel parcel) => await db.Parcels.AddAsync(parcel);

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
