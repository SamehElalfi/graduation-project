
namespace MediSource.Api.Models;

public class Message
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid SenderId { get; set; }
    public AppUser Sender { get; set; } = null!;

    public Guid ReceiverId { get; set; }
    public AppUser Receiver { get; set; } = null!;
}
