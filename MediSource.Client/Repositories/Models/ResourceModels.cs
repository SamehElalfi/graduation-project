
namespace MediSource.Client.Repositories.Models;

public record ResourceResponse(
    Guid Id,
    string Type,
    string Url,
    Guid ProductId
);

public record CreateResourceRequest(
    Guid ProductId,
    string Type,
    string Url
);
