
namespace MediSource.Api.Models;

public enum ResourceType { Pdf, Link }

public class Resource
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public ResourceType Type { get; set; }
    public string Url { get; set; } = string.Empty;

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
}
