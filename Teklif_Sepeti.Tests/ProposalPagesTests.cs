using System.Net;
using Microsoft.EntityFrameworkCore;
using Teklif_Sepeti.Models;

namespace Teklif_Sepeti.Tests;

public class ProposalPagesTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public ProposalPagesTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static Dictionary<string, string> ValidForm(string token, string customer = "Test Müşteri") => new()
    {
        ["__RequestVerificationToken"] = token,
        ["Proposal.CustomerName"] = customer,
        ["Proposal.CustomerEmail"] = "musteri@ornek.com",
        ["Proposal.ExpiryDate"] = DateTime.Today.AddDays(10).ToString("yyyy-MM-dd"),
        ["Proposal.DiscountType"] = "0",
        ["Proposal.DiscountValue"] = "10",
        ["Proposal.Items[0].Name"] = "Danışmanlık",
        ["Proposal.Items[0].Quantity"] = "2.5",   // <input type=number> noktalı gönderir
        ["Proposal.Items[0].Unit"] = "Saat",
        ["Proposal.Items[0].UnitPrice"] = "400.00",
        ["Proposal.Items[0].VATRate"] = "20",
    };

    private async Task<HttpResponseMessage> PostCreateAsync(HttpClient client, Dictionary<string, string> form)
        => await client.PostAsync("/CreateProposal", new FormUrlEncodedContent(form));

    [Fact]
    public async Task Giris_yapmadan_teklif_sayfasina_erisilemez()
    {
        _factory.EnsureSeeded();
        var client = _factory.CreateClient(new() { AllowAutoRedirect = false });
        var response = await client.GetAsync("/ProposalList");
        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Teklif_olusturulur_ondalik_miktar_dogru_okunur_ve_kdv_iskontolu_hesaplanir()
    {
        var client = _factory.CreateUserClient(TestWebApplicationFactory.UserA);
        var token = await TestWebApplicationFactory.GetAntiforgeryTokenAsync(client, "/CreateProposal");

        var response = await PostCreateAsync(client, ValidForm(token, "Kesirli Müşteri"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var saved = _factory.WithDb(db => db.Proposals.Include(p => p.Items).Single(p => p.CustomerName == "Kesirli Müşteri"));
        Assert.Equal(2.5m, saved.Items.Single().Quantity);       // tr-TR'de 25 okunmamalı
        Assert.Equal("Saat", saved.Items.Single().Unit);
        Assert.Equal(1000m, saved.TotalSubtotal);
        Assert.Equal(100m, saved.TotalDiscountAmount);
        Assert.Equal(180m, saved.TotalVATAmount);               // (1000 - 100) * %20
        Assert.Equal(1080m, saved.TotalGrandTotal);
        Assert.Matches(@"^TKLF-\d{4}-\d{4}$", saved.ProposalNumber);
    }

    [Fact]
    public async Task Teklif_numaralari_kullanici_bazinda_sirali_ve_benzersizdir()
    {
        var client = _factory.CreateUserClient(TestWebApplicationFactory.UserB);

        for (var i = 0; i < 3; i++)
        {
            var token = await TestWebApplicationFactory.GetAntiforgeryTokenAsync(client, "/CreateProposal");
            var response = await PostCreateAsync(client, ValidForm(token, $"Sıralı {i}"));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        var numbers = _factory.WithDb(db => db.Proposals
            .Where(p => p.ApplicationUserId == TestWebApplicationFactory.UserB)
            .Select(p => p.ProposalNumber!)
            .ToList());

        Assert.Equal(numbers.Count, numbers.Distinct().Count());
        Assert.Contains($"TKLF-{DateTime.Today:yyyy}-0001", numbers);
        Assert.Contains($"TKLF-{DateTime.Today:yyyy}-0003", numbers);
    }

    [Fact]
    public async Task Kalemsiz_teklif_kaydedilmez()
    {
        var client = _factory.CreateUserClient(TestWebApplicationFactory.UserA);
        var token = await TestWebApplicationFactory.GetAntiforgeryTokenAsync(client, "/CreateProposal");
        var form = ValidForm(token, "Kalemsiz");
        foreach (var key in form.Keys.Where(k => k.Contains("Items")).ToList()) form.Remove(key);

        var response = await PostCreateAsync(client, form);

        Assert.True(response.StatusCode == HttpStatusCode.OK, $"Beklenen 200, gelen {response.StatusCode} -> {response.Headers.Location}"); // form hatayla geri döner
        Assert.Contains("en az bir kalem", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
        Assert.False(_factory.WithDb(db => db.Proposals.Any(p => p.CustomerName == "Kalemsiz")));
    }

    [Fact]
    public async Task Baskasinin_teklifi_goruntulenemez_ve_pdfi_indirilemez()
    {
        var owner = _factory.CreateUserClient(TestWebApplicationFactory.UserA);
        var token = await TestWebApplicationFactory.GetAntiforgeryTokenAsync(owner, "/CreateProposal");
        await PostCreateAsync(owner, ValidForm(token, "Gizli Müşteri"));
        var id = _factory.WithDb(db => db.Proposals.Single(p => p.CustomerName == "Gizli Müşteri").Id);

        var other = _factory.CreateUserClient(TestWebApplicationFactory.UserB);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/ProposalDetails/{id}")).StatusCode);

        var otherToken = await TestWebApplicationFactory.GetAntiforgeryTokenAsync(other, "/CreateProposal");
        var pdf = await other.PostAsync($"/ProposalDetails/{id}?handler=DownloadPdf",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = otherToken }));
        Assert.Equal(HttpStatusCode.NotFound, pdf.StatusCode);
    }

    [Fact]
    public async Task Detay_sayfasi_ve_pdf_calisir()
    {
        var client = _factory.CreateUserClient(TestWebApplicationFactory.UserA);
        var token = await TestWebApplicationFactory.GetAntiforgeryTokenAsync(client, "/CreateProposal");
        await PostCreateAsync(client, ValidForm(token, "PDF Müşteri"));
        var id = _factory.WithDb(db => db.Proposals.Single(p => p.CustomerName == "PDF Müşteri").Id);

        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/ProposalDetails/{id}"));
        Assert.Contains("İskonto", html);
        Assert.Contains("₺1.080,00", html); // tr-TR para birimi biçimi (nokta binlik, virgül ondalık)

        var pdf = await client.PostAsync($"/ProposalDetails/{id}?handler=DownloadPdf",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }));
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        var bytes = await pdf.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 1000);
    }
}
