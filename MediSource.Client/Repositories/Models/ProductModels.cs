
namespace MediSource.Client.Repositories.Models;

public record ProductResponse(
    Guid Id,
    string Title,
    string Description,
    decimal Price,
    int Stock,
    string Condition,
    DateTime CreatedAt,
    Guid CategoryId,
    string CategoryName,
    Guid SellerId,
    string SellerName,
    string? ImageUrl,
    double AvgRating,
    int RatingCount
);

public record ProductDetailResponse(
    Guid Id,
    string Title,
    string Description,
    decimal Price,
    int Stock,
    string Condition,
    DateTime CreatedAt,
    Guid CategoryId,
    string CategoryName,
    Guid SellerId,
    string SellerName,
    string SellerEmail,
    string? ImageUrl,
    List<ResourceResponse> Resources,
    double AvgRating,
    int RatingCount,
    double SellerAvgRating,
    int SellerRatingCount
);

public record CreateProductRequest(
    string Title,
    string Description,
    decimal Price,
    int Stock,
    Guid CategoryId,
    string Condition,
    string? ImageUrl
);

public record UpdateProductRequest(
    string Title,
    string Description,
    decimal Price,
    int Stock,
    Guid CategoryId,
    string Condition,
    string? ImageUrl
);