using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Parcelly.Api.Data.Entities;
using Parcelly.Api.Domain;
using Parcelly.Api.Dtos;
using Parcelly.Api.Repositories;

namespace Parcelly.Api.Services;

public interface IParcelService
{
    Task<ParcelDto?> GetAsync(long id);
    Task<CourierBoardDto> GetCourierBoardAsync(int courierId, int pageSize, BoardCursor? cursor);

    Task<Parcel> CreateAsync(Parcel parcel);
    Task<ParcelDto> AssignAsync(long parcelId, int courierId);
    Task<string?> GetLabelAsync(long parcelId);
}

public class ParcelService(IParcelRepository repo) : IParcelService
{
    public async Task<ParcelDto?> GetAsync(long id)
    {
        var p = await repo.FindAsync(id);
        return p is null ? null : ToDto(p);
    }

    public async Task<CourierBoardDto> GetCourierBoardAsync(int courierId, int pageSize, BoardCursor? cursor)
    {
        var totalOpen = await repo.CountOpenParcelsAsync(courierId);
        var rows = await repo.GetBoardRowsAsync(courierId, pageSize, cursor);
        var pageItems = rows.Take(pageSize).ToList();
        string? nextCursor = null;

        if (rows.Count > pageSize)
        {
            var last = pageItems[^1].Item;
            var position = new BoardCursor(last.CreatedAt, last.ParcelId);
            nextCursor = WebEncoders.Base64UrlEncode(
                JsonSerializer.SerializeToUtf8Bytes(position));
        }

        var groups = pageItems
            .GroupBy(row => row.ServiceLevel)
            .Select(group => new BoardGroupDto(
                group.Key, group.Count(), group.Select(row => row.Item).ToList()))
            .ToList();

        return new CourierBoardDto(courierId, totalOpen, nextCursor, pageSize, groups);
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

    private static ParcelDto ToDto(Parcel p) => new(p.Id, p.TrackingCode, p.CustomerId, p.CourierId, p.ServiceLevel,
        p.Status, p.WeightGrams, p.DeclaredValueCents, p.CreatedAt, p.DeliveredAt);
}
