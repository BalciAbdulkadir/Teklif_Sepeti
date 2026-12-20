using System.ComponentModel.DataAnnotations;
using Teklif_Sepeti.Models;

namespace Teklif_Sepeti.Tests;

public class ProposalValidationTests
{
    private static List<ValidationResult> Validate(Proposal p)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(p, new ValidationContext(p), results, validateAllProperties: true);
        return results;
    }

    private static Proposal Valid() => new()
    {
        CustomerName = "Müşteri",
        ApplicationUserId = "u1",
        IssueDate = new DateTime(2026, 12, 20),
        ExpiryDate = new DateTime(2027, 1, 4),
        Items = new List<ProductService> { new() { Name = "Hizmet", Quantity = 1, UnitPrice = 100, VATRate = 20 } }
    };

    [Fact]
    public void Gecerli_teklif_hatasizdir() => Assert.Empty(Validate(Valid()));

    [Fact]
    public void Kalemsiz_teklif_gecersizdir()
    {
        var p = Valid();
        p.Items.Clear();
        Assert.Contains(Validate(p), r => r.MemberNames.Contains(nameof(Proposal.Items)));
    }

    [Fact]
    public void Yuzde_iskonto_100u_gecemez()
    {
        var p = Valid();
        p.DiscountValue = 150;
        Assert.Contains(Validate(p), r => r.MemberNames.Contains(nameof(Proposal.DiscountValue)));
    }

    [Fact]
    public void Negatif_iskonto_gecersizdir()
    {
        var p = Valid();
        p.DiscountValue = -1;
        Assert.Contains(Validate(p), r => r.MemberNames.Contains(nameof(Proposal.DiscountValue)));
    }

    [Fact]
    public void Sabit_iskonto_ara_toplamdan_buyuk_olamaz()
    {
        var p = Valid();
        p.DiscountType = DiscountType.FixedAmount;
        p.DiscountValue = 101;
        Assert.Contains(Validate(p), r => r.MemberNames.Contains(nameof(Proposal.DiscountValue)));
    }

    [Fact]
    public void Gecerlilik_tarihi_duzenlenme_tarihinden_once_olamaz()
    {
        var p = Valid();
        p.ExpiryDate = p.IssueDate.AddDays(-1);
        Assert.Contains(Validate(p), r => r.MemberNames.Contains(nameof(Proposal.ExpiryDate)));
    }
}
