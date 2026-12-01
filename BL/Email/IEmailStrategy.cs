using DTO.Dtos;

namespace BL.Email
{
    public interface IEmailStrategy
    {
        string Provider { get; }

        Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
    }
}
