namespace Parcelly.Api.Dtos;

public record ParcelDto(long Id, string TrackingCode, int CustomerId, int? CourierId, string ServiceLevel,
    string Status, int WeightGrams, long DeclaredValueCents, DateTimeOffset CreatedAt, DateTimeOffset? DeliveredAt);

public record BoardItemDto(long ParcelId, string TrackingCode, string CustomerName, string Status,
    DateTimeOffset CreatedAt, int Attempts);

public record BoardGroupDto(string ServiceLevel, int Count, IReadOnlyList<BoardItemDto> Parcels);

public record CourierBoardDto(int CourierId, int TotalOpen, int Page, int PageSize, IReadOnlyList<BoardGroupDto> Groups);

public record AssignRequest(int CourierId);

public record OverdueParcelDTO(
    long ParcelId, 
    string TrackingCode, 
    string Status, 
    int? CourierId, 
    double AgeHours);
