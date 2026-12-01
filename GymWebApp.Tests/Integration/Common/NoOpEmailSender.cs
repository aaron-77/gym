using BL.Email;
using DTO.Dtos;

namespace GymWebApp.Tests.Integration.Common;

public sealed class NoOpEmailSender : IEmailSender
{
    public Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        => Task.FromResult(EmailSendResult.Success("NoOp", "Envío deshabilitado en tests."));
}
