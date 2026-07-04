namespace MediSource.Api.Models;

public class Rating
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Stars { get; set; }          // 1–5
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public Guid ReviewerId { get; set; }
    public AppUser Reviewer { get; set; } = null!;

    public Guid SellerId { get; set; }
    public AppUser Seller { get; set; } = null!;
}
