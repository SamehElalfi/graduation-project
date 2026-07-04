using System.Net.Http.Json;
using MediSource.Client.Constants;
using MediSource.Client.Repositories.Models;

namespace MediSource.Client.Repositories;

public interface IOrderRepository
{
    Task<IEnumerable<OrderResponse>> GetMyOrdersAsync();
    Task<IEnumerable<SellerOrderResponse>> GetSellerOrdersAsync();
    Task<OrderDetailResponse?> GetOrderAsync(Guid id);
    Task<(bool Success, string? Error)> PlaceOrderAsync(PlaceOrderRequest request);
    Task<bool> ConfirmOrderAsync(Guid id);
    Task<bool> CancelOrderAsync(Guid id);
}

public class OrderRepository(HttpClient http) : IOrderRepository
{
    public async Task<IEnumerable<OrderResponse>> GetMyOrdersAsync()
        => await http.GetFromJsonAsync<IEnumerable<OrderResponse>>(ApiEndpoints.Orders.My) ?? [];

    public async Task<IEnumerable<SellerOrderResponse>> GetSellerOrdersAsync()
        => await http.GetFromJsonAsync<IEnumerable<SellerOrderResponse>>(ApiEndpoints.Orders.Seller) ?? [];

    public async Task<OrderDetailResponse?> GetOrderAsync(Guid id)
        => await http.GetFromJsonAsync<OrderDetailResponse>($"{ApiEndpoints.Orders.BaseUrl}/{id}");

    public async Task<(bool Success, string? Error)> PlaceOrderAsync(PlaceOrderRequest request)
    {
        var response = await http.PostAsJsonAsync(ApiEndpoints.Orders.BaseUrl, request);
        if (response.IsSuccessStatusCode) return (true, null);

        try
        {
            var err = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            return (false, err?.Error ?? "Failed to place order.");
        }
        catch
        {
            return (false, "Failed to place order.");
        }
    }

    public async Task<bool> ConfirmOrderAsync(Guid id)
    {
        var response = await http.PutAsJsonAsync($"{ApiEndpoints.Orders.BaseUrl}/{id}/confirm", new { });
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> CancelOrderAsync(Guid id)
    {
        var response = await http.PutAsJsonAsync($"{ApiEndpoints.Orders.BaseUrl}/{id}/cancel", new { });
        return response.IsSuccessStatusCode;
    }
}

file record ErrorResponse(string Error);
