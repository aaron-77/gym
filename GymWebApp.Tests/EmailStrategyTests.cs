using BL.Email;
using DTO.Dtos;
using GymWebApp.Tests.Integration.Helpers;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;
using NSubstitute;
using Xunit;

namespace GymWebApp.Tests
{
    public class EmailStrategyTests
    {
        private sealed class FakeStrategy : IEmailStrategy
        {
            public FakeStrategy(string provider)
            {
                Provider = provider;
            }

            public string Provider { get; }
            public EmailMessage? LastMessage { get; private set; }

            public Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
            {
                LastMessage = message;
                return Task.FromResult(EmailSendResult.Success(Provider, "ok"));
            }
        }

        private sealed class FakeLogger<T> : ILogger<T>
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => false;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
            }
        }

        [Theory]
        [InlineData(EmailSettings.MailKitProvider, true)]
        [InlineData(EmailSettings.MailKitProvider, false)]
        [InlineData(EmailSettings.SendGridProvider, true)]
        [InlineData(EmailSettings.SendGridProvider, false)]
        public async Task EmailSender_UsesConfiguredProviderAndKeepsHtmlFlag(string provider, bool isHtml)
        {
            var mailkit = new FakeStrategy(EmailSettings.MailKitProvider);
            var sendgrid = new FakeStrategy(EmailSettings.SendGridProvider);
            var sender = new EmailSender(
                new IEmailStrategy[] { mailkit, sendgrid },
                new EmailSettings { Provider = provider },
                new FakeLogger<EmailSender>());
            var message = new EmailMessage
            {
                ToEmail = "destino@example.com",
                Subject = "asunto",
                Body = "cuerpo",
                IsHtml = isHtml
            };

            var result = await sender.SendAsync(message);

            Assert.True(result.IsSuccess);
            Assert.Equal(provider, result.Provider);

            var invoked = provider == EmailSettings.MailKitProvider ? mailkit : sendgrid;
            var notInvoked = provider == EmailSettings.MailKitProvider ? sendgrid : mailkit;

            Assert.Same(message, invoked.LastMessage);
            Assert.Equal(isHtml, invoked.LastMessage!.IsHtml);
            Assert.Null(notInvoked.LastMessage);
        }

        [Fact]
        public void EmailSender_ThrowsWhenProviderHasNoStrategy()
        {
            var settings = new EmailSettings { Provider = EmailSettings.SendGridProvider };

            var ex = Assert.Throws<InvalidOperationException>(() =>
                new EmailSender(
                    new IEmailStrategy[] { new FakeStrategy(EmailSettings.MailKitProvider) },
                    settings,
                    new FakeLogger<EmailSender>()));

            Assert.Contains(EmailSettings.SendGridProvider, ex.Message);
        }

        [Fact]
        public void EmailSettings_FromEnvironment_ThrowsWhenProviderInvalid()
        {
            var values = new Dictionary<string, string?>
            {
                ["EMAIL_PROVIDER"] = "SmtpInvalido",
                ["EMAIL_FROM_EMAIL"] = "origen@example.com",
                ["MAILKIT_USERNAME"] = "usuario",
                ["MAILKIT_PASSWORD"] = "secreto"
            };

            var ex = Assert.Throws<InvalidOperationException>(() =>
                EmailSettings.FromEnvironment(EnvironmentReaderHelper.FromDictionary(values)));

            Assert.Contains("EMAIL_PROVIDER", ex.Message);
            Assert.Contains(EmailSettings.MailKitProvider, ex.Message);
            Assert.Contains(EmailSettings.SendGridProvider, ex.Message);
        }

        [Fact]
        public void EmailSettings_FromEnvironment_ThrowsWhenFromEmailMissing()
        {
            var values = new Dictionary<string, string?>
            {
                ["EMAIL_PROVIDER"] = EmailSettings.MailKitProvider,
                ["MAILKIT_USERNAME"] = "usuario",
                ["MAILKIT_PASSWORD"] = "secreto"
            };

            var ex = Assert.Throws<InvalidOperationException>(() =>
                EmailSettings.FromEnvironment(EnvironmentReaderHelper.FromDictionary(values)));

            Assert.Contains("EMAIL_FROM_EMAIL", ex.Message);
        }

        [Fact]
        public void EmailSettings_FromEnvironment_ThrowsWhenMailKitPasswordMissing()
        {
            var values = new Dictionary<string, string?>
            {
                ["EMAIL_PROVIDER"] = EmailSettings.MailKitProvider,
                ["EMAIL_FROM_EMAIL"] = "origen@example.com",
                ["MAILKIT_USERNAME"] = "usuario"
            };

            var ex = Assert.Throws<InvalidOperationException>(() =>
                EmailSettings.FromEnvironment(EnvironmentReaderHelper.FromDictionary(values)));

            Assert.Contains("MAILKIT_PASSWORD", ex.Message);
        }

        [Fact]
        public void EmailSettings_FromEnvironment_ThrowsWhenSendGridApiKeyMissing()
        {
            var values = new Dictionary<string, string?>
            {
                ["EMAIL_PROVIDER"] = EmailSettings.SendGridProvider,
                ["EMAIL_FROM_EMAIL"] = "origen@example.com"
            };

            var ex = Assert.Throws<InvalidOperationException>(() =>
                EmailSettings.FromEnvironment(EnvironmentReaderHelper.FromDictionary(values)));

            Assert.Contains("SENDGRID_API_KEY", ex.Message);
        }

        [Theory]
        [InlineData(EmailSettings.MailKitProvider)]
        [InlineData(EmailSettings.SendGridProvider)]
        public void EmailSettings_FromEnvironment_BuildsCompleteConfiguration(string provider)
        {
            var values = new Dictionary<string, string?>
            {
                ["EMAIL_PROVIDER"] = provider,
                ["EMAIL_FROM_NAME"] = "Fitness Gym",
                ["EMAIL_FROM_EMAIL"] = "origen@example.com",
                ["MAILKIT_SERVER"] = "smtp.example.com",
                ["MAILKIT_PORT"] = "2525",
                ["MAILKIT_USERNAME"] = "usuario",
                ["MAILKIT_PASSWORD"] = "secreto",
                ["SENDGRID_API_KEY"] = "clave"
            };

            var settings = EmailSettings.FromEnvironment(EnvironmentReaderHelper.FromDictionary(values));

            Assert.Equal(provider, settings.Provider);
            Assert.Equal("origen@example.com", settings.FromEmail);
            Assert.Equal("Fitness Gym", settings.FromName);
            Assert.Equal("smtp.example.com", settings.MailKitServer);
            Assert.Equal(2525, settings.MailKitPort);
            Assert.Equal("usuario", settings.MailKitUsername);
            Assert.Equal("secreto", settings.MailKitPassword);
            Assert.Equal("clave", settings.SendGridApiKey);
        }

        [Fact]
        public void CrearEmail_CreacionCorrecta()
        {
            var settings = new EmailSettings
            {
                FromName = "Fitness Gym",
                FromEmail = "origen@example.com"
            };
            var strategy = new MailKitEmailStrategy(settings, () => Substitute.For<ISmtpClient>());
            var message = new EmailMessage
            {
                ToName = "Destinatario",
                ToEmail = "destino@example.com",
                Subject = "pruebas de envio con mailkit",
                Body = "Test Body",
                IsHtml = false
            };

            var mimeMessage = strategy.BuildMessage(message);

            Assert.Equal("Fitness Gym", mimeMessage.From[0].Name);
            Assert.Equal("origen@example.com", ((MailboxAddress)mimeMessage.From[0]).Address);
            Assert.Equal("Destinatario", mimeMessage.To[0].Name);
            Assert.Equal("destino@example.com", ((MailboxAddress)mimeMessage.To[0]).Address);
            Assert.Equal("pruebas de envio con mailkit", mimeMessage.Subject);

            var body = Assert.IsType<TextPart>(mimeMessage.Body);
            Assert.Equal("Test Body", body.Text);
            Assert.Equal("plain", body.ContentType.MediaSubtype);
        }

        [Fact]
        public async Task EnviarEmail_ConClienteFalso_DevuelveExito()
        {
            var settings = new EmailSettings
            {
                FromName = "Fitness Gym",
                FromEmail = "origen@example.com",
                MailKitServer = "smtp.example.com",
                MailKitPort = 587,
                MailKitUsername = "usuario",
                MailKitPassword = "secreto"
            };
            var smtpClient = Substitute.For<ISmtpClient>();
            var strategy = new MailKitEmailStrategy(settings, () => smtpClient);
            var message = new EmailMessage
            {
                ToName = "Destinatario",
                ToEmail = "destino@example.com",
                Subject = "pruebas de envio con mailkit",
                Body = "Test Body",
                IsHtml = false
            };

            var result = await strategy.SendAsync(message);

            Assert.True(result.IsSuccess);
            Assert.Equal("Email enviado exitosamente.", result.Message);
            Assert.Equal(EmailSettings.MailKitProvider, result.Provider);

            await smtpClient.Received(1).ConnectAsync(
                settings.MailKitServer,
                settings.MailKitPort,
                SecureSocketOptions.StartTls,
                Arg.Any<CancellationToken>());
            await smtpClient.Received(1).AuthenticateAsync(
                settings.MailKitUsername,
                settings.MailKitPassword,
                Arg.Any<CancellationToken>());
            await smtpClient.Received(1).SendAsync(
                Arg.Any<MimeMessage>(),
                Arg.Any<CancellationToken>());
            await smtpClient.Received(1).DisconnectAsync(true, Arg.Any<CancellationToken>());
        }
    }
}
