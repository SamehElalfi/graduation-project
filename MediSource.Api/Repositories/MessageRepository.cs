using MediSource.Api.Data;
using MediSource.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace MediSource.Api.Repositories;

public class MessageRepository(AppDbContext context) : Repository<Message>(context), IMessageRepository
{
    public Task<List<Message>> GetByUserAsync(Guid userId, bool sent) =>
        sent
            ? Context.Messages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .Where(m => m.SenderId == userId)
                .OrderByDescending(m => m.CreatedAt)
                .ToListAsync()
            : Context.Messages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .Where(m => m.ReceiverId == userId)
                .OrderByDescending(m => m.CreatedAt)
                .ToListAsync();

    public Task<List<Message>> GetConversationsDataAsync(Guid userId) =>
        Context.Messages
            .Include(m => m.Sender)
            .Include(m => m.Receiver)
            .Where(m => m.SenderId == userId || m.ReceiverId == userId)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();

    public Task<List<Message>> GetThreadAsync(Guid userId, Guid contactId) =>
        Context.Messages
            .Include(m => m.Sender)
            .Where(m => (m.SenderId == userId && m.ReceiverId == contactId) ||
                        (m.SenderId == contactId && m.ReceiverId == userId))
            .OrderBy(m => m.CreatedAt)
            .ToListAsync();

    public Task<int> GetUnreadCountAsync(Guid userId) =>
        Context.Messages.CountAsync(m => m.ReceiverId == userId && !m.IsRead);

    public Task<Message?> GetWithParticipantsAsync(Guid id) =>
        Context.Messages
            .Include(m => m.Sender)
            .Include(m => m.Receiver)
            .FirstOrDefaultAsync(m => m.Id == id);
}
