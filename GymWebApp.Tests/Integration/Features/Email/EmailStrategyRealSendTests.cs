using BL.Email;
using DTO.Dtos;
using GymWebApp.Tests.Integration.Common;
using GymWebApp.Tests.Integration.Helpers;
using MailKit.Net.Smtp;

namespace GymWebApp.Tests.Integration.Features.Email;

public class EmailStrategyRealSendTests
{
    [RealEmailFact]
    [Trait("Category", "RealEmail")]
    public async Task EnviarEmail_EnvioExitoso()
    {
        var settings = new EmailSettings
        {
            Provider = EmailSettings.MailKitProvider,
            FromName = ConfigHelper.GetPropertyOrDefault("Email:FromName", "Fitness Gym"),
            FromEmail = ConfigHelper.GetProperty("Email:FromEmail"),
            MailKitServer = ConfigHelper.GetPropertyOrDefault("Email:MailKitServer", "smtp.gmail.com"),
            MailKitPort = int.Parse(ConfigHelper.GetPropertyOrDefault("Email:MailKitPort", "587")),
            MailKitUsername = ConfigHelper.GetProperty("Email:MailKitUsername"),
            MailKitPassword = ConfigHelper.GetProperty("Email:MailKitPassword")
        };

        var strategy = new MailKitEmailStrategy(settings, () => new SmtpClient());
        var message = new EmailMessage
        {
            ToName = ConfigHelper.GetPropertyOrDefault("Email:ToName", "Destinatario"),
            ToEmail = ConfigHelper.GetPropertyOrDefault("Email:ToEmail", settings.MailKitUsername),
            Subject = "pruebas de envio con mailkit",
            Body = "Test Body",
            IsHtml = false
        };

        var result = await strategy.SendAsync(message);

        Assert.True(result.IsSuccess, result.Message);
    }
}
