using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Teklif_Sepeti.Models;

namespace Teklif_Sepeti.Tests;

public class ProposalFeatureTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public ProposalFeatureTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<int> CreateAsync(HttpClient client, string customer, string? email = "musteri@ornek.com")
    {
        var token = await TestWebApplicationFactory.GetAntiforgeryTokenAsync(client, "/CreateProposal");
        var form = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Proposal.CustomerName"] = customer,
            ["Proposal.CustomerEmail"] = email ?? "",
            ["Proposal.CustomerAddress"] = "İstanbul",
            ["Proposal.ExpiryDate"] = DateTime.Today.AddDays(10).ToString("yyyy-MM-dd"),
            ["Proposal.DiscountType"] = "0",
            ["Proposal.DiscountValue"] = "0",
            ["Proposal.Items[0].Name"] = "Web sitesi",
            ["Proposal.Items[0].Quantity"] = "1",
            ["Proposal.Items[0].Unit"] = "Adet",
            ["Proposal.Items[0].UnitPrice"] = "1000",
            ["Proposal.Items[0].VATRate"] = "20",
        };
        var response = await client.PostAsync("/CreateProposal", new FormUrlEncodedContent(form));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return _factory.WithDb(db => db.Proposals.Where(p => p.CustomerName == customer).Max(p => p.Id));
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string url, string token, Dictionary<string, string>? extra = null)
    {
        var form = new Dictionary<string, string>(extra ?? new()) { ["__RequestVerificationToken"] = token };
        return await client.PostAsync(url, new FormUrlEncodedContent(form));
    }

    [Fact]
    public async Task Teklif_duzenlenir_kalemler_ve_toplamlar_guncellenir()
    {
        var client = _factory.CreateUserClient(TestWebApplicationFactory.UserA);
        var id = await CreateAsync(client, "Düzenlenecek");
        var number = _factory.WithDb(db => db.Proposals.Find(id)!.ProposalNumber);

        var token = await TestWebApplicationFactory.GetAntiforgeryTokenAsync(client, $"/EditProposal/{id}");
        var response = await PostAsync(client, $"/EditProposal/{id}", token, new()
        {
            ["Proposal.CustomerName"] = "Düzenlendi",
            ["Proposal.ExpiryDate"] = DateTime.Today.AddDays(30).ToString("yyyy-MM-dd"),
            ["Proposal.DiscountType"] = "1",
            ["Proposal.DiscountValue"] = "100",
            ["Proposal.Items[0].Name"] = "Tasarım",
            ["Proposal.Items[0].Quantity"] = "3",
            ["Proposal.Items[0].UnitPrice"] = "500",
            ["Proposal.Items[0].VATRate"] = "20",
            ["Proposal.Items[1].Name"] = "Kitap",
            ["Proposal.Items[1].Quantity"] = "1",
            ["Proposal.Items[1].UnitPrice"] = "100",
            ["Proposal.Items[1].VATRate"] = "10",
        });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var p = _factory.WithDb(db => db.Proposals.Include(x => x.Items).Single(x => x.Id == id));
        Assert.Equal("Düzenlendi", p.CustomerName);
        Assert.Equal(number, p.ProposalNumber); // numara değişmez
        Assert.Equal(2, p.Items.Count);
        Assert.Equal(1600m, p.TotalSubtotal);
        Assert.Equal(1500m, p.TotalNetTotal);
        // 100 TL iskonto: %20 grubu 1500'ün 93,75'i -> 1406,25 * %20 = 281,25; %10 grubu 93,75 * %10 = 9,38
        Assert.Equal(290.63m, p.TotalVATAmount);
        Assert.NotNull(p.UpdatedAt);
        Assert.Equal(2, _factory.WithDb(db => db.ProductServices.Count(i => i.ProposalId == id)));
    }

    [Fact]
    public async Task Baskasinin_teklifi_duzenlenemez()
    {
        var owner = _factory.CreateUserClient(TestWebApplicationFactory.UserA);
        var id = await CreateAsync(owner, "Başkasının");

        var other = _factory.CreateUserClient(TestWebApplicationFactory.UserB);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/EditProposal/{id}")).StatusCode);
    }

    [Fact]
    public async Task Teklif_kopyalanir_yeni_numara_ve_taslak_durumla()
    {
        var client = _factory.CreateUserClient(TestWebApplicationFactory.UserA);
        var id = await CreateAsync(client, "Kopyalanacak");
        var token = await TestWebApplicationFactory.GetAntiforgeryTokenAsync(client, $"/ProposalDetails/{id}");

        var response = await PostAsync(client, $"/ProposalDetails/{id}?handler=Duplicate", token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var copies = _factory.WithDb(db => db.Proposals.Include(p => p.Items).Where(p => p.CustomerName == "Kopyalanacak").OrderBy(p => p.Id).ToList());
        Assert.Equal(2, copies.Count);
        Assert.NotEqual(copies[0].ProposalNumber, copies[1].ProposalNumber);
        Assert.Equal(ProposalStatus.Draft, copies[1].Status);
        Assert.Equal(copies[0].TotalGrandTotal, copies[1].TotalGrandTotal);
        Assert.Single(copies[1].Items);
        Assert.Contains($"/EditProposal/{copies[1].Id}", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Durum_degistirilir()
    {
        var client = _factory.CreateUserClient(TestWebApplicationFactory.UserA);
        var id = await CreateAsync(client, "Durumlu");
        var token = await TestWebApplicationFactory.GetAntiforgeryTokenAsync(client, $"/ProposalDetails/{id}");

        await PostAsync(client, $"/ProposalDetails/{id}?handler=SetStatus&status=Accepted", token);

        Assert.Equal(ProposalStatus.Accepted, _factory.WithDb(db => db.Proposals.Find(id)!.Status));
    }

    [Fact]
    public async Task Teklif_eposta_ile_pdf_ekiyle_gonderilir_ve_durum_gonderildi_olur()
    {
        var client = _factory.CreateUserClient(TestWebApplicationFactory.UserA);
        var id = await CreateAsync(client, "Mail Müşteri", "mail@musteri.com");
        var token = await TestWebApplicationFactory.GetAntiforgeryTokenAsync(client, $"/ProposalDetails/{id}");

        var response = await PostAsync(client, $"/ProposalDetails/{id}?handler=SendEmail", token, new() { ["message"] = "Merhaba <b>test</b>" });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var mail = _factory.Emails.Sent.Single(m => m.To == "mail@musteri.com");
        Assert.NotNull(mail.Attachment);
        Assert.Equal("application/pdf", mail.Attachment!.ContentType);
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(mail.Attachment.Content, 0, 4));
        Assert.DoesNotContain("<b>test</b>", mail.Body); // kullanıcı mesajı HTML-encode edilir

        var p = _factory.WithDb(db => db.Proposals.Find(id)!);
        Assert.Equal(ProposalStatus.Sent, p.Status);
        Assert.NotNull(p.SentDate);
    }

    [Fact]
    public async Task Eposta_adresi_olmayan_teklif_gonderilmez()
    {
        var client = _factory.CreateUserClient(TestWebApplicationFactory.UserA);
        var id = await CreateAsync(client, "Mailsiz Müşteri", email: null);
        var token = await TestWebApplicationFactory.GetAntiforgeryTokenAsync(client, $"/ProposalDetails/{id}");

        await PostAsync(client, $"/ProposalDetails/{id}?handler=SendEmail", token);

        Assert.Equal(ProposalStatus.Draft, _factory.WithDb(db => db.Proposals.Find(id)!.Status));
    }

    [Fact]
    public async Task Liste_arama_ve_durum_filtresi_calisir()
    {
        var client = _factory.CreateUserClient(TestWebApplicationFactory.UserB);
        await CreateAsync(client, "Aranan Zeytin A.Ş.");
        await CreateAsync(client, "Başka Firma");

        var html = WebUtility.HtmlDecode(await client.GetStringAsync("/ProposalList?q=zeytin"));
        Assert.Contains("Aranan Zeytin A.Ş.", html);
        Assert.DoesNotContain("Başka Firma", html);

        var rejected = WebUtility.HtmlDecode(await client.GetStringAsync("/ProposalList?status=Rejected"));
        Assert.Contains("Aramanıza uyan teklif bulunamadı", rejected);
    }

    [Fact]
    public async Task Musteri_listesi_yalnizca_kendi_musterilerini_doner()
    {
        var a = _factory.CreateUserClient(TestWebApplicationFactory.UserA);
        await CreateAsync(a, "A'nın Müşterisi");

        var b = _factory.CreateUserClient(TestWebApplicationFactory.UserB);
        var json = await b.GetStringAsync("/ProposalList?handler=Customers");
        var names = JsonSerializer.Deserialize<JsonElement>(json).EnumerateArray().Select(e => e.GetProperty("name").GetString()).ToList();

        Assert.DoesNotContain("A'nın Müşterisi", names);
    }

    [Fact]
    public async Task Ana_sayfa_ozet_gosterir()
    {
        var client = _factory.CreateUserClient(TestWebApplicationFactory.UserA);
        await CreateAsync(client, "Ana Sayfa Müşterisi");

        var html = WebUtility.HtmlDecode(await client.GetStringAsync("/"));
        Assert.Contains("Son Teklifler", html);
        Assert.Contains("Ana Sayfa Müşterisi", html);
    }
}
