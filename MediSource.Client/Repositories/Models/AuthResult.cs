namespace MediSource.Client.Repositories.Models;

public record AuthResult(
    bool     Success,
    string?  Token,
    string?  Email,
    string?  FullName,
    string?  Role,
    string?  Error,
    bool     RequiresEmailConfirmation = false
);
