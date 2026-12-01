using BL.Email;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using GymWebApp.Tests.Integration.Common;
using FitnessCenterDbContext = DataAccess.EntityFramework.FitnessCenterDbContext;

namespace GymWebApp.Tests.Integration;

public class ClasesApiProductionWebApplicationFactory<TProgram> : WebApplicationFactory<TProgram> where TProgram : class
{
    private readonly string _connectionString;

    public ClasesApiProductionWebApplicationFactory()
    {
        _connectionString = TestContainerHelper.Instance.ConnectionString;
        
        Environment.SetEnvironmentVariable("SECRET_TOKEN_KEY", "__development_secret_key_replace_for_production__");
        Environment.SetEnvironmentVariable("EMAIL_PROVIDER", "MailKit");
        Environment.SetEnvironmentVariable("EMAIL_FROM_EMAIL", "no-reply@tests.local");
        Environment.SetEnvironmentVariable("MAILKIT_SERVER", "127.0.0.1");
        Environment.SetEnvironmentVariable("MAILKIT_PORT", "1");
        Environment.SetEnvironmentVariable("MAILKIT_USERNAME", "no-reply@tests.local");
        Environment.SetEnvironmentVariable("MAILKIT_PASSWORD", "not-used");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", _connectionString);

        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddJsonFile("appsettings.Testing.json", optional: false, reloadOnChange: true);
        });

        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<FitnessCenterDbContext>));

            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<FitnessCenterDbContext>(options =>
                options.UseSqlServer(_connectionString));

            var emailSenderDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(IEmailSender));

            if (emailSenderDescriptor != null)
            {
                services.Remove(emailSenderDescriptor);
            }

            services.AddScoped<IEmailSender, NoOpEmailSender>();
        });

        // Cambiar a Production para activar Rate Limiter
        builder.UseEnvironment("Production");
    }
}
