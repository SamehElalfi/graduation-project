using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediSource.Api.DTOs;
using MediSource.Api.Hubs;
using MediSource.Api.Models;
using MediSource.Api.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace MediSource.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MessagesController(
    IMessageRepository messageRepo,
    IUserRepository userRepo,
    IHubContext<ChatHub> hub) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<MessageDetail>> Send(SendMessageRequest request)
    {
        var senderId = GetUserId();
        if (senderId == null) return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Body))
            return BadRequest(new { error = "Body cannot be empty" });

        var recipient = await userRepo.FindByEmailAsync(request.RecipientEmail);
        if (recipient == null)
            return NotFound(new { error = "Recipient not found" });

        if (recipient.Id == senderId.Value)
            return BadRequest(new { error = "Cannot send a message to yourself" });

        var sender = await userRepo.FindByIdAsync(senderId.Value);

        var message = new Message
        {
            SenderId   = senderId.Value,
            ReceiverId = recipient.Id,
            Subject    = string.IsNullOrWhiteSpace(request.Subject) ? "" : request.Subject,
            Body       = request.Body
        };

        await messageRepo.AddAsync(message);
        await messageRepo.SaveChangesAsync();

        var chatMsg = new ChatMessage(
            message.Id, sender!.Id, sender.FullName, recipient.Id,
            message.Body, false, message.CreatedAt);

        await hub.Clients.Group(recipient.Id.ToString()).SendAsync("ReceiveMessage", chatMsg);

        return CreatedAtAction(nameof(GetMessage), new { id = message.Id },
            MapDetail(message, sender, recipient));
    }

    [HttpGet("conversations")]
    public async Task<ActionResult<IEnumerable<ConversationSummary>>> GetConversations()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var messages = await messageRepo.GetConversationsDataAsync(userId.Value);

        var conversations = messages
            .GroupBy(m => m.SenderId == userId.Value ? m.ReceiverId : m.SenderId)
            .Select(g =>
            {
                var latest  = g.First();
                var contact = latest.SenderId == userId.Value ? latest.Receiver : latest.Sender;
                var unread  = g.Count(m => m.ReceiverId == userId.Value && !m.IsRead);
                var preview = latest.Body.Length > 60 ? latest.Body[..60] + "…" : latest.Body;
                return new ConversationSummary(contact.Id, contact.FullName, contact.Email!,
                    preview, latest.CreatedAt, unread);
            })
            .OrderByDescending(c => c.LastAt);

        return Ok(conversations);
    }

    [HttpGet("thread/{contactId:guid}")]
    public async Task<ActionResult<IEnumerable<ChatMessage>>> GetThread(Guid contactId)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var messages = await messageRepo.GetThreadAsync(userId.Value, contactId);

        var unread = messages.Where(m => m.ReceiverId == userId.Value && !m.IsRead).ToList();
        if (unread.Count > 0)
        {
            unread.ForEach(m => m.IsRead = true);
            await messageRepo.SaveChangesAsync();
        }

        return Ok(messages.Select(m =>
            new ChatMessage(m.Id, m.SenderId, m.Sender.FullName, m.ReceiverId, m.Body, m.IsRead, m.CreatedAt)));
    }

    [HttpGet("inbox")]
    public async Task<ActionResult<IEnumerable<MessageSummary>>> GetInbox()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var messages = await messageRepo.GetByUserAsync(userId.Value, sent: false);
        return Ok(messages.Select(m => new MessageSummary(
            m.Id, m.Sender.FullName, m.Sender.Email!, m.Receiver.FullName, m.Receiver.Email!,
            m.Subject, m.IsRead, m.CreatedAt)));
    }

    [HttpGet("sent")]
    public async Task<ActionResult<IEnumerable<MessageSummary>>> GetSent()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var messages = await messageRepo.GetByUserAsync(userId.Value, sent: true);
        return Ok(messages.Select(m => new MessageSummary(
            m.Id, m.Sender.FullName, m.Sender.Email!, m.Receiver.FullName, m.Receiver.Email!,
            m.Subject, m.IsRead, m.CreatedAt)));
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<int>> GetUnreadCount()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        return Ok(await messageRepo.GetUnreadCountAsync(userId.Value));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MessageDetail>> GetMessage(Guid id)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var message = await messageRepo.GetWithParticipantsAsync(id);
        if (message == null) return NotFound();

        if (message.SenderId != userId.Value && message.ReceiverId != userId.Value)
            return Forbid();

        if (message.ReceiverId == userId.Value && !message.IsRead)
        {
            message.IsRead = true;
            await messageRepo.SaveChangesAsync();
        }

        return Ok(MapDetail(message, message.Sender, message.Receiver));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteMessage(Guid id)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var message = await messageRepo.GetByIdAsync(id);
        if (message == null) return NotFound();

        if (message.SenderId != userId.Value && message.ReceiverId != userId.Value)
            return Forbid();

        messageRepo.Remove(message);
        await messageRepo.SaveChangesAsync();
        return NoContent();
    }

    private static MessageDetail MapDetail(Message m, AppUser sender, AppUser receiver) =>
        new(m.Id, sender.FullName, sender.Email!, receiver.FullName, receiver.Email!,
            m.Subject, m.Body, m.IsRead, m.CreatedAt);

    private Guid? GetUserId()
    {
        var idClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                   ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idClaim, out var id) ? id : null;
    }
}
