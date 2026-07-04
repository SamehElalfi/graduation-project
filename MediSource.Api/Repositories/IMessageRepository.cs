using MediSource.Api.Models;

namespace MediSource.Api.Repositories;

public interface IMessageRepository : IRepository<Message>
{
    Task<List<Message>> GetByUserAsync(Guid userId, bool sent);
    Task<List<Message>> GetConversationsDataAsync(Guid userId);
    Task<List<Message>> GetThreadAsync(Guid userId, Guid contactId);
    Task<int> GetUnreadCountAsync(Guid userId);
    Task<Message?> GetWithParticipantsAsync(Guid id);
}
