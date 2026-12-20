using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;
using Teklif_Sepeti.Data;
using Teklif_Sepeti.Infrastructure;
using Teklif_Sepeti.Models;
using Teklif_Sepeti.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = true;
    options.SignIn.RequireConfirmedEmail = true;

    // Kaba kuvvet (brute force) saldırılarına karşı hesap kilitleme
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

    options.User.RequireUniqueEmail = true;
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<TurkishIdentityErrorDescriber>();

// SMTP ayarları: şifre appsettings.json'da DEĞİL, User Secrets veya ortam değişkeninde tutulur.
// dotnet user-secrets set "SmtpSettings:Password" "<uygulama-şifresi>"
// veya ortam değişkeni: SmtpSettings__Password
builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection("SmtpSettings"));
builder.Services.AddTransient<EmailSender>();
builder.Services.AddTransient<IEmailSender>(sp => sp.GetRequiredService<EmailSender>());
builder.Services.AddTransient<ProposalMailer>();

builder.Services.AddRazorPages()
    .AddMvcOptions(options =>
    {
        // tr-TR kültüründe ondalık sayılar (12.50 / 12,50) doğru okunsun
        options.ModelBinderProviders.Insert(0, new InvariantDecimalModelBinderProvider());
    });
QuestPDF.Settings.License = LicenseType.Community;

var app = builder.Build();

// Bekleyen migration'ları uygulama açılırken otomatik uygula (ayrıca 'dotnet ef database update' çalıştırmaya gerek kalmaz).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (db.Database.IsRelational())
    {
        db.Database.Migrate();
    }
}

// Para birimi ve tarih biçimleri sunucunun diline bakmadan her zaman Türkçe olsun.
var trCulture = new CultureInfo("tr-TR");
CultureInfo.DefaultThreadCurrentCulture = trCulture;
CultureInfo.DefaultThreadCurrentUICulture = trCulture;
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trCulture),
    SupportedCultures = new[] { trCulture },
    SupportedUICultures = new[] { trCulture }
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.Run();

// Entegrasyon testlerinin WebApplicationFactory<Program> ile erişebilmesi için
public partial class Program { }
