using DTO.Dtos;
using Microsoft.Extensions.Logging;

namespace BL.Email
{
    public sealed class EmailSender : IEmailSender
    {
        private readonly IReadOnlyDictionary<string, IEmailStrategy> _strategies;
        private readonly string _activeProvider;
        private readonly ILogger<EmailSender> _logger;

        public EmailSender(
            IEnumerable<IEmailStrategy> strategies,
            EmailSettings settings,
            ILogger<EmailSender> logger)
        {
            _strategies = strategies.ToDictionary(s => s.Provider, StringComparer.OrdinalIgnoreCase);
            _activeProvider = settings.Provider;
            _logger = logger;

            if (!_strategies.ContainsKey(_activeProvider))
            {
                throw new InvalidOperationException(
                    $"No hay estrategia de correo registrada para el provider '{_activeProvider}'.");
            }
        }

        public Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            var strategy = _strategies[_activeProvider];
            _logger.LogInformation(
                "Enviando correo provider={Provider} to={To}",
                _activeProvider,
                message.ToEmail);

            return strategy.SendAsync(message, cancellationToken);
        }
    }
}
