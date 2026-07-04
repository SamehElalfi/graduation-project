namespace MediSource.Client.Repositories.Models;

public record SendMessageRequest(
    string RecipientEmail,
    string Subject,
    string Body
);

public record MessageSummary(
    Guid Id,
    string SenderName,
    string SenderEmail,
    string RecipientName,
    string RecipientEmail,
    string Subject,
    bool IsRead,
    DateTime CreatedAt
);

public record MessageDetail(
    Guid Id,
    string SenderName,
    string SenderEmail,
    string RecipientName,
    string RecipientEmail,
    string Subject,
    string Body,
    bool IsRead,
    DateTime CreatedAt
);

public record ConversationSummary(
    Guid ContactId,
    string ContactName,
    string ContactEmail,
    string LastMessage,
    DateTime LastAt,
    int UnreadCount
);

public record ChatMessage(
    Guid Id,
    Guid SenderId,
    string SenderName,
    Guid ReceiverId,
    string Body,
    bool IsRead,
    DateTime CreatedAt
);
