using Parcelly.Api.Data.Entities;
using Parcelly.Api.Domain;
using Parcelly.Api.Dtos;
using Parcelly.Api.Repositories;

namespace Parcelly.Api.Services;

public interface IParcelService
{
    Task<ParcelDto?> GetAsync(long id);
    Task<CourierBoardDto> GetCourierBoardAsync(int courierId, int page, int pageSize);
    Task<Parcel> CreateAsync(Parcel parcel);
    Task<ParcelDto> AssignAsync(long parcelId, int courierId);
    Task<string?> GetLabelAsync(long parcelId);
    Task<List<OverdueParcelDTO>?> GetOverdueParcelsAsync(
        int hubId,
        DateTimeOffset asOf,
        int olderThanHours,
        int limit
    );
}

public class ParcelService(IParcelRepository repo) : IParcelService
{
    public async Task<ParcelDto?> GetAsync(long id)
    {
        var p = await repo.FindAsync(id);
        return p is null ? null : ToDto(p);
    }

    public async Task<CourierBoardDto> GetCourierBoardAsync(int courierId, int page, int pageSize)
    {
        var parcels = await repo.GetOpenParcelsForCourierAsync(courierId);

        var items = new List<(string ServiceLevel, BoardItemDto Item)>();
        foreach (var p in parcels)
        {
            var customer = await repo.FindCustomerAsync(p.CustomerId);
            var attempts = await repo.CountAttemptsAsync(p.Id);
            items.Add((p.ServiceLevel, new BoardItemDto(p.Id, p.TrackingCode, customer?.Name ?? "?", p.Status, p.CreatedAt, attempts)));
        }

        var pageItems = items.OrderBy(i => i.Item.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var groups = pageItems
            .GroupBy(i => i.ServiceLevel)
            .Select(g => new BoardGroupDto(g.Key, g.Count(), g.Select(x => x.Item).ToList()))
            .ToList();

        return new CourierBoardDto(courierId, items.Count, page, pageSize, groups);
    }

    public async Task<Parcel> CreateAsync(Parcel parcel)
    {
        parcel.CreatedAt = DateTimeOffset.UtcNow;
        await repo.AddAsync(parcel);
        await repo.SaveChangesAsync();
        parcel.TrackingCode = TrackingCode.For(parcel.Id);
        await repo.SaveChangesAsync();
        return parcel;
    }

    public async Task<ParcelDto> AssignAsync(long parcelId, int courierId)
    {
        var parcel = await repo.FindAsync(parcelId);
        parcel!.CourierId = courierId;
        parcel.Status = ParcelStatuses.Assigned;
        await repo.SaveChangesAsync();
        return ToDto(parcel);
    }

    public async Task<string?> GetLabelAsync(long parcelId)
    {
        var parcel = await repo.FindAsync(parcelId);
        if (parcel is null) return null;
        var customer = await repo.FindCustomerAsync(parcel.CustomerId);
        return LabelFormatter.Format(parcel, customer!);
    }

    public async Task<List<OverdueParcelDTO>?> GetOverdueParcelsAsync(
        int hubId,
        DateTimeOffset asOf,
        int olderThanHours,
        int limit
    )
    {
        var hubExist = await repo.HubExist(hubId);
        if(!hubExist)
        {
            return null;
        }

        var cutoff = asOf.ToUniversalTime().AddHours(-olderThanHours);

        var parcels = await repo.GetOverdueAsync(
            hubId,
            cutoff,
            limit
        );
        return parcels.Select( p => new OverdueParcelDTO(
            p.Id,
            p.TrackingCode,
            p.Status,
            p.CourierId,
            Math.Round((asOf - p.CreatedAt).TotalHours, 1)
        )).ToList();
    }

    private static ParcelDto ToDto(Parcel p) => new(p.Id, p.TrackingCode, p.CustomerId, p.CourierId, p.ServiceLevel,
        p.Status, p.WeightGrams, p.DeclaredValueCents, p.CreatedAt, p.DeliveredAt);

    
}
