using GymWebApp.Tests.Integration.Common;

namespace GymWebApp.Tests.Integration.Helpers;

public sealed class RealEmailFactAttribute : FactAttribute
{
    private const string EnableVariable = "RUN_REAL_EMAIL_TESTS";

    public RealEmailFactAttribute()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable(EnableVariable),
                "true",
                StringComparison.OrdinalIgnoreCase))
        {
            Skip = $"Test manual. Definí {EnableVariable}=true y poblá los user-secrets Email:* para ejecutarlo.";
            return;
        }

        var requiredKeys = new[]
        {
            "Email:FromEmail",
            "Email:MailKitUsername",
            "Email:MailKitPassword"
        };

        var missing = requiredKeys
            .Where(key => string.IsNullOrWhiteSpace(ConfigHelper.GetPropertyOrDefault(key, string.Empty)))
            .ToArray();

        if (missing.Length > 0)
        {
            Skip = $"Faltan user-secrets de correo: {string.Join(", ", missing)}.";
        }
    }
}
