using DTO.Dtos;

namespace BL.Email
{
    public interface IEmailSender
    {
        Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
    }
}
