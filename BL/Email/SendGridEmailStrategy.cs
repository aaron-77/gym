using DTO.Dtos;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace BL.Email
{
    public sealed class SendGridEmailStrategy : IEmailStrategy
    {
        private readonly EmailSettings _settings;

        public SendGridEmailStrategy(EmailSettings settings)
        {
            _settings = settings;
        }

        public string Provider => EmailSettings.SendGridProvider;

        public async Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            try
            {
                var client = new SendGridClient(_settings.SendGridApiKey);
                var from = new EmailAddress(_settings.FromEmail, _settings.FromName);
                var to = new EmailAddress(message.ToEmail, message.ToName);

                var msg = message.IsHtml
                    ? MailHelper.CreateSingleEmail(from, to, message.Subject, null, message.Body)
                    : MailHelper.CreateSingleEmail(from, to, message.Subject, message.Body, null);

                var response = await client.SendEmailAsync(msg, cancellationToken);

                return response.IsSuccessStatusCode
                    ? EmailSendResult.Success(Provider, "Email enviado exitosamente.")
                    : EmailSendResult.Failure(Provider, $"SendGrid respondió con código {(int)response.StatusCode}.");
            }
            catch (Exception ex)
            {
                return EmailSendResult.Failure(Provider, ex.Message);
            }
        }
    }
}
