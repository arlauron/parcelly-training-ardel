using Microsoft.EntityFrameworkCore;
using Parcelly.Api.Data;
using Parcelly.Api.Data.Entities;
using Parcelly.Api.Domain;
using Parcelly.Api.Dtos;

namespace Parcelly.Api.Repositories;

public interface IParcelRepository
{
    Task<Parcel?> FindAsync(long id);
    Task<List<Parcel>> GetOpenParcelsForCourierAsync(int courierId);
    public Task<int> CountOpenParcelsAsync(int courierId);
    Task<Customer?> FindCustomerAsync(int customerId);
    Task<Courier?> FindCourierAsync(int courierId);
    Task<int> CountAttemptsAsync(long parcelId);
    Task AddAsync(Parcel parcel);
    Task SaveChangesAsync();

    Task<List<BoardRow>> GetBoardRowsAsync(int courierId, int pageSize, BoardCursor? cursor);
}

public class ParcelRepository(ParcellyDbContext db) : IParcelRepository
{
    public Task<Parcel?> FindAsync(long id) => db.Parcels.FirstOrDefaultAsync(p => p.Id == id);

    public Task<List<Parcel>> GetOpenParcelsForCourierAsync(int courierId) =>
        db.Parcels.AsNoTracking().Where(p => p.CourierId == courierId && ParcelStatuses.Open.Contains(p.Status)).ToListAsync();

    public Task<Customer?> FindCustomerAsync(int customerId) => db.Customers.FirstOrDefaultAsync(c => c.Id == customerId);

    public Task<Courier?> FindCourierAsync(int courierId) => db.Couriers.FirstOrDefaultAsync(c => c.Id == courierId);

    public Task<int> CountAttemptsAsync(long parcelId) => db.DeliveryAttempts.CountAsync(a => a.ParcelId == parcelId);

    public async Task AddAsync(Parcel parcel) => await db.Parcels.AddAsync(parcel);

    public Task SaveChangesAsync() => db.SaveChangesAsync();

    public Task<List<BoardRow>> GetBoardRowsAsync(int courierId, int pageSize, BoardCursor? cursor)
    {
        var openParcels = db.Parcels
            .AsNoTracking()
            .Where(p => p.CourierId == courierId &&
                        ParcelStatuses.Open.Contains(p.Status));
        if (cursor is not null)
        {
            openParcels = openParcels.Where(p =>
                p.CreatedAt > cursor.CreatedAt ||
                (p.CreatedAt == cursor.CreatedAt && p.Id > cursor.ParcelId));
        }

        return openParcels
            .OrderBy(p => p.CreatedAt)
            .ThenBy(p => p.Id)
            .Take(pageSize + 1)
            .Select(p => new BoardRow(
                p.ServiceLevel,
                new BoardItemDto(
                    p.Id,
                    p.TrackingCode,
                    db.Customers.Where(c => c.Id == p.CustomerId).Select(c => c.Name).FirstOrDefault() ?? "?",
                    p.Status,
                    p.CreatedAt,
                    db.DeliveryAttempts.Count(a => a.ParcelId == p.Id))))
            .ToListAsync();
    }
    public Task<int> CountOpenParcelsAsync(int courierId) =>
        db.Parcels.CountAsync(p =>
            p.CourierId == courierId &&
            ParcelStatuses.Open.Contains(p.Status));
}
