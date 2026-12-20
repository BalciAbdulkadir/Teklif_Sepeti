using Teklif_Sepeti.Models;
using Teklif_Sepeti.Services;

namespace Teklif_Sepeti.Tests;

public class ProposalCalculatorTests
{
    private static Proposal Make(DiscountType type, decimal discount, params (decimal qty, decimal price, decimal vat)[] items) => new()
    {
        DiscountType = type,
        DiscountValue = discount,
        Items = items.Select(i => new ProductService { Name = "x", Quantity = i.qty, UnitPrice = i.price, VATRate = i.vat }).ToList()
    };

    [Fact]
    public void Iskontosuz_teklifte_kdv_ara_toplam_uzerinden_hesaplanir()
    {
        var p = Make(DiscountType.Percentage, 0, (2, 100, 20));
        ProposalCalculator.Calculate(p);

        Assert.Equal(200m, p.TotalSubtotal);
        Assert.Equal(0m, p.TotalDiscountAmount);
        Assert.Equal(200m, p.TotalNetTotal);
        Assert.Equal(40m, p.TotalVATAmount);
        Assert.Equal(240m, p.TotalGrandTotal);
    }

    [Fact]
    public void Yuzde_iskonto_kdv_matrahindan_dusulur()
    {
        // 1000 TL, %10 iskonto -> matrah 900, KDV %20 = 180 (eski kod 200 hesaplıyordu)
        var p = Make(DiscountType.Percentage, 10, (1, 1000, 20));
        ProposalCalculator.Calculate(p);

        Assert.Equal(100m, p.TotalDiscountAmount);
        Assert.Equal(900m, p.TotalNetTotal);
        Assert.Equal(180m, p.TotalVATAmount);
        Assert.Equal(1080m, p.TotalGrandTotal);
    }

    [Fact]
    public void Farkli_kdv_oranlarinda_iskonto_satir_tutarlari_oraninda_dagitilir()
    {
        // 200 TL %20 + 50 TL %10, %10 iskonto
        var p = Make(DiscountType.Percentage, 10, (2, 100, 20), (1, 50, 10));
        ProposalCalculator.Calculate(p);

        var breakdown = ProposalCalculator.GetVatBreakdown(p);
        Assert.Equal(2, breakdown.Count);
        Assert.Equal(new VatLine(10, 45m, 4.5m), breakdown[0]);
        Assert.Equal(new VatLine(20, 180m, 36m), breakdown[1]);

        Assert.Equal(225m, p.TotalNetTotal);
        Assert.Equal(40.5m, p.TotalVATAmount);
        Assert.Equal(265.5m, p.TotalGrandTotal);
    }

    [Fact]
    public void Sabit_iskonto_ara_toplami_asamaz()
    {
        var p = Make(DiscountType.FixedAmount, 5000, (1, 100, 20));
        ProposalCalculator.Calculate(p);

        Assert.Equal(100m, p.TotalDiscountAmount);
        Assert.Equal(0m, p.TotalNetTotal);
        Assert.Equal(0m, p.TotalGrandTotal);
    }

    [Fact]
    public void Negatif_iskonto_sifir_sayilir()
    {
        var p = Make(DiscountType.FixedAmount, -50, (1, 100, 20));
        ProposalCalculator.Calculate(p);

        Assert.Equal(0m, p.TotalDiscountAmount);
        Assert.Equal(120m, p.TotalGrandTotal);
    }

    [Fact]
    public void Kesirli_miktar_ve_yuvarlama_dogru_calisir()
    {
        // 2,5 saat x 333,33 = 833,325 -> 833,33
        var p = Make(DiscountType.Percentage, 0, (2.5m, 333.33m, 20));
        ProposalCalculator.Calculate(p);

        Assert.Equal(833.33m, p.TotalSubtotal);
        Assert.Equal(166.67m, p.TotalVATAmount);
        Assert.Equal(1000m, p.TotalGrandTotal);
    }

    [Fact]
    public void Bos_teklif_sifir_doner()
    {
        var p = Make(DiscountType.Percentage, 10);
        ProposalCalculator.Calculate(p);

        Assert.Equal(0m, p.TotalGrandTotal);
    }
}
