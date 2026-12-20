using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Teklif_Sepeti.Models
{
    public enum DiscountType
    {
        [Display(Name = "Yüzde (%)")]
        Percentage,
        [Display(Name = "Sabit Tutar (₺)")]
        FixedAmount
    }

    public enum ProposalStatus
    {
        [Display(Name = "Taslak")]
        Draft = 0,
        [Display(Name = "Gönderildi")]
        Sent = 1,
        [Display(Name = "Kabul Edildi")]
        Accepted = 2,
        [Display(Name = "Reddedildi")]
        Rejected = 3
    }

    public class Proposal : IValidatableObject
    {
        public int Id { get; set; }

        // --- MÜŞTERİ VE TEKLİF BİLGİLERİ ---
        [Display(Name = "Teklif Numarası")]
        [StringLength(50)]
        public string? ProposalNumber { get; set; }

        [Required(ErrorMessage = "Müşterinin adını girmelisin")]
        [StringLength(200)]
        [Display(Name = "Müşteri Adı/Şirketi")]
        public string CustomerName { get; set; } = string.Empty;

        [Display(Name = "Müşteri E-Postası")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi gir")]
        [StringLength(256)]
        public string? CustomerEmail { get; set; }

        [Display(Name = "Müşteri Adresi")]
        [StringLength(500)]
        public string? CustomerAddress { get; set; }

        [Display(Name = "Düzenlenme Tarihi")]
        [DataType(DataType.Date)]
        public DateTime IssueDate { get; set; }

        [Display(Name = "Geçerlilik Tarihi")]
        [DataType(DataType.Date)]
        public DateTime ExpiryDate { get; set; }

        [Display(Name = "Notlar")]
        [StringLength(4000)]
        public string? Notes { get; set; }

        // --- DURUM ---
        [Display(Name = "Durum")]
        [ValidateNever]
        public ProposalStatus Status { get; set; } = ProposalStatus.Draft;

        [Display(Name = "Gönderilme Tarihi")]
        [ValidateNever]
        public DateTime? SentDate { get; set; }

        [Display(Name = "Son Güncelleme")]
        [ValidateNever]
        public DateTime? UpdatedAt { get; set; }

        /// <summary>Kabul/red almamış ve geçerlilik tarihi geçmiş teklif.</summary>
        [NotMapped]
        public bool IsExpired =>
            (Status == ProposalStatus.Draft || Status == ProposalStatus.Sent) && ExpiryDate.Date < DateTime.Today;

        // --- İSKONTO ALANLARI ---
        [Display(Name = "İskonto Tipi")]
        public DiscountType DiscountType { get; set; } = DiscountType.Percentage;

        [Display(Name = "İskonto Değeri")]
        [Range(typeof(decimal), "0", "1000000000000", ErrorMessage = "İskonto negatif olamaz", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
        public decimal DiscountValue { get; set; } = 0;

        // --- HESAPLANMIŞ TOPLAMLAR (sunucuda ProposalCalculator ile hesaplanır) ---
        public decimal TotalSubtotal { get; set; }       // Ara Toplam (iskontosuz, KDV hariç)
        public decimal TotalDiscountAmount { get; set; } // İskonto Tutarı
        public decimal TotalNetTotal { get; set; }       // Net Toplam = KDV matrahı (Ara Toplam - İskonto)
        public decimal TotalVATAmount { get; set; }      // KDV (iskontolu matrah üzerinden)
        public decimal TotalGrandTotal { get; set; }     // Genel Toplam (Net Toplam + KDV)

        public ICollection<ProductService> Items { get; set; } = new List<ProductService>();

        // Teklifi oluşturan kullanıcı. Formdan değil sunucuda atanır; bu yüzden [Required] yok
        // (olsaydı model doğrulaması hep başarısız olur ve IValidatableObject kuralları atlanırdı).
        [ValidateNever]
        public string ApplicationUserId { get; set; } = string.Empty;

        [ForeignKey("ApplicationUserId")]
        [ValidateNever]
        public ApplicationUser? ApplicationUser { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Items == null || Items.Count == 0)
            {
                yield return new ValidationResult("Teklifte en az bir kalem olmalı.", new[] { nameof(Items) });
            }

            if (DiscountType == DiscountType.Percentage && DiscountValue > 100)
            {
                yield return new ValidationResult("Yüzde iskonto 100'den büyük olamaz.", new[] { nameof(DiscountValue) });
            }

            if (DiscountType == DiscountType.FixedAmount && Items != null)
            {
                var subtotal = Items.Sum(i => i.CalculatedSubtotal);
                if (DiscountValue > subtotal)
                {
                    yield return new ValidationResult("Sabit iskonto ara toplamdan büyük olamaz.", new[] { nameof(DiscountValue) });
                }
            }

            if (IssueDate != default && ExpiryDate != default && ExpiryDate.Date < IssueDate.Date)
            {
                yield return new ValidationResult("Geçerlilik tarihi düzenlenme tarihinden önce olamaz.", new[] { nameof(ExpiryDate) });
            }
        }
    }
}
