using API.DTOs;
using API.Entities;
using API.Extensions;
using API.Helpers;
using API.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    public class MessagesController(IMessageRepository messageRepository, 
            IMemberRepository memberRepository) : BaseApiController
    {   
        [HttpPost]
        public async Task<ActionResult<MessageDto>> CreateMessage(CreateMessageDto createMessageDto)
        {
            var senderId = User.GetMemberId();


            var sender = await memberRepository.GetMemberByIdAsync(senderId);
            var recipient = await memberRepository.GetMemberByIdAsync(createMessageDto.RecipientId);

            if(recipient == null || sender == null ||senderId == createMessageDto.RecipientId) 
                return BadRequest("Cannot send this messages.");

            
            var message = new Message
            {
                Sender = sender,
                Recipient = recipient,
                SenderId = senderId,
                RecipientId = createMessageDto.RecipientId,
                Content = createMessageDto.Content
            };

            messageRepository.AddMessage(message);

            if(await messageRepository.SaveAllAsync()) return Ok(message.ToDto());

            return BadRequest("Failed to send message.");
        }
        [HttpGet]
        public async Task<ActionResult<PaginatedResult<MessageDto>>> GetMessagesForUser([FromQuery] MessageParams messageParams)
        {
            messageParams.MemberId = User.GetMemberId();

            return await messageRepository.GetMessagesForUser(messageParams);

        }

        [HttpGet("thred/{recipientId}")]
        public async Task<ActionResult<IReadOnlyList<MessageDto>>> GetMessageThread(string recipientId)
        {
            var currentUserId = User.GetMemberId();

            return Ok(await messageRepository.GetMessageThread(currentUserId, recipientId));
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteMessage(string id)
        {
            var memberId = User.GetMemberId();

            var message = await messageRepository.GetMessage(id);

            if (message == null) return BadRequest("Cannot delete this message.");

            if(message.SenderId != memberId && message.RecipientId != memberId) 
                return BadRequest("You cannot delete this message.");
            
            if(message.SenderId == memberId) message.SenderDeleted = true;
            if(message.RecipientId == memberId) message.RecipientDeleted = true;

            if (message is { SenderDeleted: true, RecipientDeleted: true })
            {
                messageRepository.DeleteMessage(message);
            }
            if (await messageRepository.SaveAllAsync()) return Ok();
            return BadRequest("Failed to delete message.");
        }

    }
}
