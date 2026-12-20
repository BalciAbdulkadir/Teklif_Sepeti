using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Teklif_Sepeti.Data;
using Teklif_Sepeti.Models;
using Teklif_Sepeti.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace Teklif_Sepeti.Tests;

/// <summary>
/// Uygulamayı bellek içi SQLite ve sahte kimlik doğrulamayla ayağa kaldırır.
/// İstekteki "X-Test-User" başlığı hangi kullanıcı olarak giriş yapıldığını belirler.
/// </summary>
public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string UserA = "user-a";
    public const string UserB = "user-b";

    public FakeEmailSender Emails { get; } = new();

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public TestWebApplicationFactory()
    {
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();
            services.AddDbContext<ApplicationDbContext>(o => o.UseSqlite(_connection));

            services.RemoveAll<EmailSender>();
            services.AddSingleton(Emails);
            services.AddTransient<EmailSender>(sp => sp.GetRequiredService<FakeEmailSender>());

            services.AddAuthentication(o =>
            {
                o.DefaultAuthenticateScheme = TestAuthHandler.Scheme;
                o.DefaultChallengeScheme = TestAuthHandler.Scheme;
                o.DefaultScheme = TestAuthHandler.Scheme;
            }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.Scheme, _ => { });
        });
    }

    public void EnsureSeeded()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.Migrate();
        foreach (var id in new[] { UserA, UserB })
        {
            if (db.Users.Find(id) == null)
            {
                db.Users.Add(new ApplicationUser
                {
                    Id = id,
                    UserName = $"{id}@test.local",
                    NormalizedUserName = $"{id}@TEST.LOCAL".ToUpperInvariant(),
                    Email = $"{id}@test.local",
                    NormalizedEmail = $"{id}@TEST.LOCAL".ToUpperInvariant(),
                    EmailConfirmed = true,
                    CompanyName = $"{id} Ltd.",
                    CompanyTaxOffice = "Kadıköy",
                    CompanyTaxNumber = "1234567890",
                    SecurityStamp = Guid.NewGuid().ToString()
                });
            }
        }
        db.SaveChanges();
    }

    public HttpClient CreateUserClient(string userId)
    {
        EnsureSeeded();
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("X-Test-User", userId);
        return client;
    }

    public T WithDb<T>(Func<ApplicationDbContext, T> action)
    {
        using var scope = Services.CreateScope();
        return action(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    public static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string url)
    {
        var html = await client.GetStringAsync(url);
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(match.Success, "Antiforgery token bulunamadı: " + url);
        return match.Groups[1].Value;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}

public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string Scheme = "Test";

    public TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-User", out var user) || string.IsNullOrEmpty(user))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user!),
            new Claim(ClaimTypes.Name, $"{user}@test.local")
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme)));
    }
}

/// <summary>E-postaları göndermek yerine bellekte tutar.</summary>
public class FakeEmailSender : EmailSender
{
    public FakeEmailSender()
        : base(Options.Create(new SmtpSettings()), NullLogger<EmailSender>.Instance, new FakeHostEnvironment()) { }

    public List<(string To, string Subject, string Body, EmailAttachment? Attachment)> Sent { get; } = new();

    public override Task SendEmailAsync(string email, string subject, string htmlMessage, EmailAttachment? attachment)
    {
        lock (Sent) Sent.Add((email, subject, htmlMessage, attachment));
        return Task.CompletedTask;
    }

    private class FakeHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
