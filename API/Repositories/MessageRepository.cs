using System;
using API.Data;
using API.DTOs;
using API.Entities;
using API.Extensions;
using API.Helpers;
using API.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace API.Repositories;

public class MessageRepository(AppDbContext context) : IMessageRepository
{
    public void AddMessage(Message message)
    {
        context.Messages.Add(message);
    }

    public void DeleteMessage(Message message)
    {
        context.Messages.Remove(message);
    }

    public async Task<Message?> GetMessage(string id)
    {
        return await context.Messages.FindAsync(id);
    }

    public async Task<PaginatedResult<MessageDto>> GetMessagesForUser(MessageParams messageParams)
    {
       var query = context.Messages
            .OrderByDescending(m => m.MessageSent)
            .AsQueryable(); 
        query = messageParams.Container switch
        {
            "Inbox" => query.Where(m => m.RecipientId == messageParams.MemberId 
                    && m.RecipientDeleted == false),
            "Outbox" => query.Where(m => m.SenderId == messageParams.MemberId 
                    && m.SenderDeleted == false),
            _ => query.Where(m => m.RecipientId == messageParams.MemberId && m.DateRead == null)
        };

        var messageQuery = query.Select(MessageExtensions.ToDtoProjection());

        return await PaginationHelper.CreateAsync(messageQuery, 
                    messageParams.PageNumber, messageParams.PageSize);
    }

    public async Task<IReadOnlyList<MessageDto>> GetMessageThread(string currentUserId, string recipientId)
    {
        await context.Messages
            .Where(m => m.RecipientId == currentUserId && m.SenderId == recipientId
                && m.DateRead == null)
            .ExecuteUpdateAsync(setter => setter
            .SetProperty(m => m.DateRead, m => DateTime.UtcNow));

        return await context.Messages
            .Where(m => (m.RecipientId == currentUserId && m.RecipientDeleted == false 
                && m.SenderId == recipientId) ||
            (m.RecipientId == recipientId && m.SenderDeleted == false 
                && m.SenderId == currentUserId))
            .OrderBy(m => m.MessageSent)
            .Select(MessageExtensions.ToDtoProjection())
            .ToListAsync();
           
    }

    public async Task<bool> SaveAllAsync()
    {
        return await context.SaveChangesAsync() > 0;
    }
}
