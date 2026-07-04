
namespace MediSource.Api.Models;

public enum ProductCondition { New, Used }

public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public ProductCondition Condition { get; set; } = ProductCondition.New;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public Guid SellerId { get; set; }
    public AppUser Seller { get; set; } = null!;

    public string? ImageUrl { get; set; }

    public bool IsDeleted { get; set; } = false;

    public ICollection<Resource> Resources { get; set; } = [];
    public ICollection<OrderItem> OrderItems { get; set; } = [];
    public ICollection<Rating> Ratings { get; set; } = [];
}