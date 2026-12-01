namespace BL.Email
{
    public sealed class EmailSettings
    {
        public const string MailKitProvider = "MailKit";
        public const string SendGridProvider = "SendGrid";

        public string Provider { get; init; } = MailKitProvider;
        public string FromName { get; init; } = "Fitness Gym";
        public string FromEmail { get; init; } = string.Empty;
        public string MailKitServer { get; init; } = "smtp.gmail.com";
        public int MailKitPort { get; init; } = 587;
        public string MailKitUsername { get; init; } = string.Empty;
        public string MailKitPassword { get; init; } = string.Empty;
        public string SendGridApiKey { get; init; } = string.Empty;

        public static EmailSettings FromEnvironment(Func<string, string?>? getEnvironmentVariable = null)
        {
            Func<string, string?> readEnv = getEnvironmentVariable
                ?? (key => Environment.GetEnvironmentVariable(key));

            var providerRaw = Read(readEnv, "EMAIL_PROVIDER");
            var provider = string.IsNullOrWhiteSpace(providerRaw) ? MailKitProvider : providerRaw.Trim();

            if (!provider.Equals(MailKitProvider, StringComparison.OrdinalIgnoreCase) &&
                !provider.Equals(SendGridProvider, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"EMAIL_PROVIDER inválida: '{providerRaw}'. Valores permitidos: {MailKitProvider}, {SendGridProvider}.");
            }

            provider = provider.Equals(SendGridProvider, StringComparison.OrdinalIgnoreCase)
                ? SendGridProvider
                : MailKitProvider;

            var fromName = Read(readEnv, "EMAIL_FROM_NAME");
            if (string.IsNullOrWhiteSpace(fromName))
            {
                fromName = "Fitness Gym";
            }

            var fromEmail = Read(readEnv, "EMAIL_FROM_EMAIL");

            var server = Read(readEnv, "MAILKIT_SERVER");
            if (string.IsNullOrWhiteSpace(server))
            {
                server = "smtp.gmail.com";
            }

            var portRaw = Read(readEnv, "MAILKIT_PORT");
            var port = 587;
            if (!string.IsNullOrWhiteSpace(portRaw) &&
                (!int.TryParse(portRaw, out port) || port < 1 || port > 65535))
            {
                throw new InvalidOperationException(
                    $"MAILKIT_PORT inválido: '{portRaw}'. Debe ser un puerto numérico entre 1 y 65535.");
            }

            var username = Read(readEnv, "MAILKIT_USERNAME");
            var password = Read(readEnv, "MAILKIT_PASSWORD");
            var apiKey = Read(readEnv, "SENDGRID_API_KEY");

            var missing = new List<string>();
            if (string.IsNullOrWhiteSpace(fromEmail))
            {
                missing.Add("EMAIL_FROM_EMAIL");
            }

            if (provider == MailKitProvider)
            {
                if (string.IsNullOrWhiteSpace(username))
                {
                    missing.Add("MAILKIT_USERNAME");
                }

                if (string.IsNullOrWhiteSpace(password))
                {
                    missing.Add("MAILKIT_PASSWORD");
                }
            }
            else if (string.IsNullOrWhiteSpace(apiKey))
            {
                missing.Add("SENDGRID_API_KEY");
            }

            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Faltan variables de entorno de correo requeridas: {string.Join(", ", missing)}.");
            }

            return new EmailSettings
            {
                Provider = provider,
                FromName = fromName,
                FromEmail = fromEmail,
                MailKitServer = server,
                MailKitPort = port,
                MailKitUsername = username,
                MailKitPassword = password,
                SendGridApiKey = apiKey
            };
        }

        private static string Read(Func<string, string?> readEnv, string key) =>
            (readEnv(key) ?? string.Empty).Trim();
    }
}
