using Teklif_Sepeti.Models;

namespace Teklif_Sepeti.Services
{
    /// <summary>KDV oranına göre matrah ve KDV dökümü.</summary>
    public record VatLine(decimal Rate, decimal TaxBase, decimal VatAmount);

    /// <summary>
    /// Teklif toplamlarının tek doğru kaynağı.
    /// KDV Kanunu md. 25 gereği iskonto KDV matrahından düşülür: iskonto, kalemlere satır
    /// tutarları oranında dağıtılır ve KDV iskontolu tutar üzerinden hesaplanır.
    /// </summary>
    public static class ProposalCalculator
    {
        public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

        public static decimal CalculateSubtotal(Proposal proposal) =>
            proposal.Items.Sum(i => i.CalculatedSubtotal);

        public static decimal CalculateDiscount(Proposal proposal, decimal subtotal)
        {
            var discount = proposal.DiscountType == DiscountType.Percentage
                ? Round(subtotal * proposal.DiscountValue / 100m)
                : Round(proposal.DiscountValue);

            // İskonto asla negatif olamaz ve ara toplamı aşamaz
            return Math.Clamp(discount, 0m, subtotal);
        }

        public static IReadOnlyList<VatLine> GetVatBreakdown(Proposal proposal)
        {
            var subtotal = CalculateSubtotal(proposal);
            var discount = CalculateDiscount(proposal, subtotal);

            return proposal.Items
                .GroupBy(i => i.VATRate)
                .OrderBy(g => g.Key)
                .Select(g =>
                {
                    var groupSubtotal = g.Sum(i => i.CalculatedSubtotal);
                    var groupDiscount = subtotal == 0 ? 0 : discount * groupSubtotal / subtotal;
                    var taxBase = Round(groupSubtotal - groupDiscount);
                    return new VatLine(g.Key, taxBase, Round(taxBase * g.Key / 100m));
                })
                .ToList();
        }

        /// <summary>Teklifin tüm toplam alanlarını hesaplayıp yazar.</summary>
        public static void Calculate(Proposal proposal)
        {
            var subtotal = CalculateSubtotal(proposal);
            var discount = CalculateDiscount(proposal, subtotal);
            var vat = GetVatBreakdown(proposal).Sum(v => v.VatAmount);
            var net = subtotal - discount;

            proposal.TotalSubtotal = subtotal;
            proposal.TotalDiscountAmount = discount;
            proposal.TotalNetTotal = net;
            proposal.TotalVATAmount = vat;
            proposal.TotalGrandTotal = net + vat;
        }
    }
}
