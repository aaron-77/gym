using DTO.Dtos;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace BL.Email
{
    public sealed class MailKitEmailStrategy : IEmailStrategy
    {
        private readonly EmailSettings _settings;
        private readonly Func<ISmtpClient> _smtpClientFactory;

        public MailKitEmailStrategy(EmailSettings settings, Func<ISmtpClient> smtpClientFactory)
        {
            _settings = settings;
            _smtpClientFactory = smtpClientFactory;
        }

        public string Provider => EmailSettings.MailKitProvider;

        public async Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            try
            {
                var mimeMessage = BuildMessage(message);
                var client = _smtpClientFactory();

                try
                {
                    await client.ConnectAsync(
                        _settings.MailKitServer,
                        _settings.MailKitPort,
                        SecureSocketOptions.StartTls,
                        cancellationToken);
                    await client.AuthenticateAsync(
                        _settings.MailKitUsername,
                        _settings.MailKitPassword,
                        cancellationToken);
                    await client.SendAsync(mimeMessage, cancellationToken);
                    await client.DisconnectAsync(true, cancellationToken);
                }
                finally
                {
                    if (client is IDisposable disposable)
                    {
                        disposable.Dispose();
                    }
                }

                return EmailSendResult.Success(Provider, "Email enviado exitosamente.");
            }
            catch (Exception ex)
            {
                return EmailSendResult.Failure(Provider, ex.Message);
            }
        }

        internal MimeMessage BuildMessage(EmailMessage message)
        {
            var mimeMessage = new MimeMessage();
            mimeMessage.From.Add(new MailboxAddress(_settings.FromName, _settings.FromEmail));
            mimeMessage.To.Add(new MailboxAddress(message.ToName, message.ToEmail));
            mimeMessage.Subject = message.Subject;
            mimeMessage.Body = new TextPart(message.IsHtml ? "html" : "plain")
            {
                Text = message.Body
            };

            return mimeMessage;
        }
    }
}
