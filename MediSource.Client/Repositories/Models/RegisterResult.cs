namespace MediSource.Client.Repositories.Models;

public record RegisterResult(
    bool                    Success,
    string?                 Error  = null,
    IEnumerable<string>?    Errors = null
);
