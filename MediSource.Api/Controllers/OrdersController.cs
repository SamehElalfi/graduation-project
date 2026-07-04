using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediSource.Api.DTOs;
using MediSource.Api.Models;
using MediSource.Api.Repositories;
using MediSource.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediSource.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController(IOrderRepository orderRepo, IProductRepository productRepo, IEmailService emailService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Buyer,Admin")]
    public async Task<ActionResult<OrderDetailResponse>> PlaceOrder(PlaceOrderRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var product = await productRepo.GetByIdAsync(request.ProductId);
        if (product == null) return NotFound(new { error = "Product not found" });

        if (request.Quantity <= 0)
            return BadRequest(new { error = "Quantity must be greater than zero" });

        if (product.Stock < request.Quantity)
            return BadRequest(new { error = "Insufficient stock" });

        product.Stock -= request.Quantity;

        var order = new Order
        {
            BuyerId     = userId.Value,
            TotalAmount = product.Price * request.Quantity,
            Items       =
            [
                new OrderItem
                {
                    ProductId = product.Id,
                    Quantity  = request.Quantity,
                    UnitPrice = product.Price
                }
            ]
        };

        await orderRepo.AddAsync(order);
        await orderRepo.SaveChangesAsync();
        await orderRepo.LoadItemsWithProductAsync(order);

        var buyerEmail = User.FindFirstValue(JwtRegisteredClaimNames.Email)
                      ?? User.FindFirstValue(ClaimTypes.Email);
        var buyerName  = User.FindFirstValue("fullName") ?? buyerEmail ?? "Customer";
        if (buyerEmail != null)
        {
            try
            {
                await emailService.SendOrderPlacedAsync(
                    buyerEmail, buyerName, order.Id,
                    product.Title, request.Quantity, product.Price,
                    order.TotalAmount, order.CreatedAt);
            }
            catch { /* email failure must not fail the order */ }
        }

        return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, MapDetail(order));
    }

    [HttpGet("me")]
    [Authorize(Roles = "Buyer,Admin")]
    public async Task<ActionResult<IEnumerable<OrderResponse>>> GetMyOrders()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var orders = await orderRepo.GetByBuyerAsync(userId.Value);
        return Ok(orders.Select(o =>
            new OrderResponse(o.Id, o.Status.ToString(), o.TotalAmount, o.CreatedAt, o.BuyerId)));
    }

    [HttpGet("seller")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<ActionResult<IEnumerable<SellerOrderResponse>>> GetSellerOrders()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var orders = await orderRepo.GetBySellerAsync(userId.Value);

        var response = orders.Select(o => new SellerOrderResponse(
            o.Id, o.Status.ToString(), o.TotalAmount, o.CreatedAt,
            o.Buyer.FullName, o.Buyer.Email!,
            o.Items
                .Where(i => i.Product.SellerId == userId.Value)
                .Select(i => new OrderItemResponse(i.Id, i.ProductId, i.Product.Title, i.Quantity, i.UnitPrice, !i.Product.IsDeleted))
                .ToList()
        )).ToList();

        return Ok(response);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Buyer,Admin")]
    public async Task<ActionResult<OrderDetailResponse>> GetOrder(Guid id)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var order = await orderRepo.GetWithItemsAsync(id);
        if (order == null) return NotFound();

        var userRole = User.FindFirstValue(ClaimTypes.Role);
        if (order.BuyerId != userId.Value && userRole != "Admin")
            return Forbid();

        return Ok(MapDetail(order));
    }

    [HttpPut("{id:guid}/confirm")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<IActionResult> ConfirmOrder(Guid id)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var order = await orderRepo.GetWithItemsAsync(id);
        if (order == null) return NotFound();

        var userRole = User.FindFirstValue(ClaimTypes.Role);
        if (!order.Items.Any(i => i.Product.SellerId == userId.Value) && userRole != "Admin")
            return Forbid();

        if (order.Status != OrderStatus.Pending)
            return BadRequest(new { error = "Only pending orders can be confirmed" });

        order.Status = OrderStatus.Confirmed;
        await orderRepo.SaveChangesAsync();

        var buyer = order.Buyer;
        if (buyer?.Email != null)
        {
            var item = order.Items.First();
            try
            {
                await emailService.SendOrderConfirmedAsync(
                    buyer.Email, buyer.FullName, order.Id,
                    item.Product.Title, item.Quantity, order.TotalAmount);
            }
            catch { /* email failure must not fail the confirmation */ }
        }

        return NoContent();
    }

    [HttpPut("{id:guid}/cancel")]
    [Authorize(Roles = "Buyer,Admin")]
    public async Task<IActionResult> CancelOrder(Guid id)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var order = await orderRepo.GetWithItemsAsync(id);
        if (order == null) return NotFound();

        var userRole = User.FindFirstValue(ClaimTypes.Role);
        if (order.BuyerId != userId.Value && userRole != "Admin")
            return Forbid();

        if (order.Status != OrderStatus.Pending)
            return BadRequest(new { error = "Only pending orders can be cancelled" });

        order.Status = OrderStatus.Cancelled;
        foreach (var item in order.Items)
            item.Product.Stock += item.Quantity;

        await orderRepo.SaveChangesAsync();
        return NoContent();
    }

    private static OrderDetailResponse MapDetail(Order order) =>
        new(
            order.Id, order.Status.ToString(), order.TotalAmount, order.CreatedAt, order.BuyerId,
            order.Items.Select(i =>
                new OrderItemResponse(i.Id, i.ProductId, i.Product.Title, i.Quantity, i.UnitPrice, !i.Product.IsDeleted)).ToList()
        );

    private Guid? GetUserId()
    {
        var idClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                   ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idClaim, out var id) ? id : null;
    }
}
