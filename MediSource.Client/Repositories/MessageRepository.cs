using System.Net.Http.Json;
using MediSource.Client.Constants;
using MediSource.Client.Repositories.Models;

namespace MediSource.Client.Repositories;

public interface IMessageRepository
{
    Task<IEnumerable<MessageSummary>> GetInboxAsync();
    Task<IEnumerable<MessageSummary>> GetSentAsync();
    Task<int> GetUnreadCountAsync();
    Task<MessageDetail?> GetMessageAsync(Guid id);
    Task<IEnumerable<ConversationSummary>> GetConversationsAsync();
    Task<IEnumerable<ChatMessage>> GetThreadAsync(Guid contactId);
    Task<(bool Success, string? Error)> SendAsync(SendMessageRequest request);
    Task<bool> DeleteAsync(Guid id);
}

public class MessageRepository(HttpClient http) : IMessageRepository
{
    public async Task<IEnumerable<MessageSummary>> GetInboxAsync()
        => await http.GetFromJsonAsync<IEnumerable<MessageSummary>>(ApiEndpoints.Messages.Inbox) ?? [];

    public async Task<IEnumerable<MessageSummary>> GetSentAsync()
        => await http.GetFromJsonAsync<IEnumerable<MessageSummary>>(ApiEndpoints.Messages.Sent) ?? [];

    public async Task<int> GetUnreadCountAsync()
        => await http.GetFromJsonAsync<int>(ApiEndpoints.Messages.UnreadCount);

    public async Task<MessageDetail?> GetMessageAsync(Guid id)
        => await http.GetFromJsonAsync<MessageDetail>($"{ApiEndpoints.Messages.BaseUrl}/{id}");

    public async Task<IEnumerable<ConversationSummary>> GetConversationsAsync()
        => await http.GetFromJsonAsync<IEnumerable<ConversationSummary>>(ApiEndpoints.Messages.Conversations) ?? [];

    public async Task<IEnumerable<ChatMessage>> GetThreadAsync(Guid contactId)
        => await http.GetFromJsonAsync<IEnumerable<ChatMessage>>(ApiEndpoints.Messages.Thread(contactId)) ?? [];

    public async Task<(bool Success, string? Error)> SendAsync(SendMessageRequest request)
    {
        var response = await http.PostAsJsonAsync(ApiEndpoints.Messages.BaseUrl, request);
        if (response.IsSuccessStatusCode) return (true, null);

        try
        {
            var err = await response.Content.ReadFromJsonAsync<MsgError>();
            return (false, err?.Error ?? "Failed to send message.");
        }
        catch { return (false, "Failed to send message."); }
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var response = await http.DeleteAsync($"{ApiEndpoints.Messages.BaseUrl}/{id}");
        return response.IsSuccessStatusCode;
    }
}

file record MsgError(string Error);
