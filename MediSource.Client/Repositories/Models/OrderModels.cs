
namespace MediSource.Client.Repositories.Models;

public record PlaceOrderRequest(
    Guid ProductId,
    int Quantity
);

public record OrderItemResponse(
    Guid Id,
    Guid ProductId,
    string ProductTitle,
    int Quantity,
    decimal UnitPrice,
    bool ProductAvailable
);

public record OrderResponse(
    Guid Id,
    string Status,
    decimal TotalAmount,
    DateTime CreatedAt,
    Guid BuyerId
);

public record OrderDetailResponse(
    Guid Id,
    string Status,
    decimal TotalAmount,
    DateTime CreatedAt,
    Guid BuyerId,
    List<OrderItemResponse> Items
);

public record SellerOrderResponse(
    Guid Id,
    string Status,
    decimal TotalAmount,
    DateTime CreatedAt,
    string BuyerName,
    string BuyerEmail,
    List<OrderItemResponse> Items
);
