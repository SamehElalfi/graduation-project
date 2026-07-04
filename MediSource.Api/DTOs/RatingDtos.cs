namespace MediSource.Api.DTOs;

public record SubmitRatingRequest(
    Guid ProductId,
    int Stars,
    string? Comment
);

public record RatingResponse(
    Guid Id,
    string ReviewerName,
    int Stars,
    string? Comment,
    DateTime CreatedAt
);

public record ProductRatingsResponse(
    double AvgRating,
    int Count,
    bool CanRate,
    bool HasRated,
    IEnumerable<RatingResponse> Items
);

public record SellerRatingsResponse(
    double AvgRating,
    int Count
);
