using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Teklif_Sepeti.Models
{
    // Teklifteki tek bir kalem (ürün veya hizmet)
    public class ProductService
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Bir açıklama yazmalısın")]
        [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir")]
        [Display(Name = "Açıklama")]
        public string Name { get; set; } = string.Empty;

        // decimal: 2,5 saat veya 12,75 m² gibi kesirli miktarlar girilebilsin
        [Range(typeof(decimal), "0.01", "1000000000", ErrorMessage = "Miktar sıfırdan büyük olmalı", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
        [Display(Name = "Miktar")]
        public decimal Quantity { get; set; } = 1;

        [StringLength(20)]
        [Display(Name = "Birim")]
        public string? Unit { get; set; } = "Adet";

        [Range(typeof(decimal), "0.01", "1000000000000", ErrorMessage = "Fiyat sıfırdan büyük olmalı", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
        [Display(Name = "Birim Fiyat (KDV Hariç)")]
        public decimal UnitPrice { get; set; }

        [Range(typeof(decimal), "0", "100", ErrorMessage = "KDV oranı 0-100 arasında olmalı", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
        [Display(Name = "KDV (%)")]
        public decimal VATRate { get; set; } = 20;

        // İskonto öncesi satır toplamı (KDV hariç). Veritabanına yazılmaz, her zaman hesaplanır.
        [NotMapped]
        [Display(Name = "Satır Toplamı")]
        public decimal CalculatedSubtotal => Math.Round(Quantity * UnitPrice, 2, MidpointRounding.AwayFromZero);

        public int ProposalId { get; set; }
        public Proposal? Proposal { get; set; }
    }
}
