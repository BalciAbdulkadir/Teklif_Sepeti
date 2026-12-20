using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Teklif_Sepeti.Models;
using Teklif_Sepeti.Services;

namespace Teklif_Sepeti.Documents
{
    public class ProposalDocument : IDocument
    {
        public Proposal Model { get; }
        public ApplicationUser User { get; }

        public ProposalDocument(Proposal model, ApplicationUser user)
        {
            Model = model;
            User = user;
        }

        private static readonly CultureInfo Tr = new("tr-TR");

        public DocumentMetadata GetMetadata() => new()
        {
            Title = $"Teklif {Model.ProposalNumber}",
            Author = User.CompanyName ?? User.Email ?? "Teklif Sepeti",
            Language = "tr-TR"
        };

        public void Compose(IDocumentContainer container)
        {
            container
                .Page(page =>
                {
                    page.MarginHorizontal(40);
                    page.MarginVertical(30);

                    page.Header().Element(ComposeHeader);
                    page.Content().Element(ComposeContent);
                    page.Footer().Element(ComposeFooter);
                });
        }

        // --- HATA DÜZELTMESİ BURADA ---
        // 'container' (Header) sadece tek bir çocuk alabilir.
        // Bu yüzden 'Row' ve 'BorderBottom'u tek bir 'Column' içine sardık.
        void ComposeHeader(IContainer container)
        {
            container.Column(col => // <-- YENİ EKLENEN ANA SÜTUN
            {
                // Sütunun 1. elemanı (Satır)
                col.Item().Row(row =>
                {
                    // Sol Taraf: Teklifi Veren (Sizin Şirket Bilgileri)
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text(User.CompanyName ?? User.Email ?? "Firma Adı")
                            .Bold().FontSize(20).FontColor(Colors.Blue.Darken2);

                        if (!string.IsNullOrWhiteSpace(User.CompanyAddress))
                            col.Item().Text(User.CompanyAddress);
                        if (!string.IsNullOrWhiteSpace(User.CompanyTaxOffice) || !string.IsNullOrWhiteSpace(User.CompanyTaxNumber))
                            col.Item().Text($"V.D.: {User.CompanyTaxOffice ?? "-"}  V.No: {User.CompanyTaxNumber ?? "-"}");
                        col.Item().Text(User.Email ?? "");
                        if (!string.IsNullOrWhiteSpace(User.PhoneNumber))
                            col.Item().Text(User.PhoneNumber);
                    });

                    // Sağ Taraf: Teklif Başlığı
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().AlignRight().Text("Fiyat Teklifi")
                            .Bold().FontSize(22).FontColor(Colors.Grey.Darken1);

                        col.Item().AlignRight().Text(Model.ProposalNumber ?? $"#{Model.Id}")
                            .SemiBold().FontSize(14);
                        col.Item().AlignRight().Text($"Tarih: {Model.IssueDate:dd.MM.yyyy}");
                        col.Item().AlignRight().Text($"Geçerlilik: {Model.ExpiryDate:dd.MM.yyyy}");
                    });
                });

                // Sütunun 2. elemanı (Alt Çizgi)
                col.Item().PaddingTop(10).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
            });
        }
        // --- HATA DÜZELTMESİ BİTTİ ---

        void ComposeContent(IContainer container)
        {
            container.PaddingVertical(20).Column(col =>
            {
                // Müşteri Bilgileri
                col.Item().Element(ComposeCustomerInfo);

                // Mektup Metni
                col.Item().PaddingTop(25).Column(introCol =>
                {
                    introCol.Item().Text($"Sayın {Model.CustomerName},")
                        .SemiBold().FontSize(14);

                    introCol.Item().PaddingTop(10).Text(
                        $"{User.CompanyName ?? "Firmamız"} tarafından {Model.CustomerName} için hazırlanan fiyat teklifidir. " +
                        "Aşağıda adı geçen ürün ve hizmetlerin birim fiyatları KDV hariçtir; KDV tutarı toplamlar bölümünde ayrıca gösterilmiştir."
                    ).FontSize(10);

                    // Şartlı İskonto Metni
                    if (Model.DiscountValue > 0)
                    {
                        string discountText = "";
                        if (Model.DiscountType == DiscountType.Percentage)
                        {
                            discountText = $"%{Model.DiscountValue:0.##}";
                        }
                        else
                        {
                            discountText = Model.TotalDiscountAmount.ToString("C2", Tr);
                        }

                        introCol.Item().PaddingTop(5).Text(
                            $"(Ara toplam üzerinden {discountText} iskonto uygulanmıştır.)"
                        ).Italic().FontSize(10);
                    }
                });

                // Ürün/Hizmet Tablosu
                col.Item().PaddingTop(25).Element(ComposeTable);

                // Toplamlar Bölümü
                col.Item().AlignRight().Element(ComposeTotals);

                // Notlar Bölümü
                if (!string.IsNullOrWhiteSpace(Model.Notes))
                    col.Item().PaddingTop(25).Element(ComposeNotes);

                // İmza Bölümü
                col.Item().PaddingTop(40).Element(ComposeSignature);
            });
        }

        // MÜŞTERİ BİLGİLERİ (KİME)
        void ComposeCustomerInfo(IContainer container)
        {
            container.ShowEntire().Column(col =>
            {
                col.Item().Text("TEKLİF ALAN (MÜŞTERİ)")
                    .SemiBold().FontSize(10).FontColor(Colors.Grey.Darken1);

                col.Item().Text(Model.CustomerName).Bold();
                if (!string.IsNullOrWhiteSpace(Model.CustomerAddress))
                    col.Item().Text(Model.CustomerAddress);
                if (!string.IsNullOrWhiteSpace(Model.CustomerEmail))
                    col.Item().Text(Model.CustomerEmail);
            });
        }

        // ÜRÜN TABLOSU
        void ComposeTable(IContainer container)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(5); // Açıklama
                    columns.ConstantColumn(70); // Miktar + birim
                    columns.ConstantColumn(80); // Birim Fiyat
                    columns.ConstantColumn(50); // KDV
                    columns.ConstantColumn(90); // Ara Toplam
                });

                // Başlık
                table.Header(header =>
                {
                    header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Açıklama");
                    header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignCenter().Text("Miktar");
                    header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Birim Fiyat*");
                    header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignCenter().Text("KDV");
                    header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Satır Toplamı");
                });

                // Satırlar
                foreach (var item in Model.Items)
                {
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                        .Text(item.Name);

                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                        .AlignCenter().Text($"{item.Quantity.ToString("0.##", Tr)} {item.Unit}".Trim());

                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                        .AlignRight().Text(item.UnitPrice.ToString("C", Tr));

                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                        .AlignCenter().Text($"%{item.VATRate.ToString("0.##", Tr)}");

                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                        .AlignRight().Text(item.CalculatedSubtotal.ToString("C", Tr));
                }

                table.Footer(footer =>
                {
                    footer.Cell().ColumnSpan(5).PaddingTop(3).Text("* Birim fiyatlar KDV hariçtir.").FontSize(8).FontColor(Colors.Grey.Darken1);
                });
            });
        }

        // GENEL TOPLAMLAR BÖLÜMÜ
        void ComposeTotals(IContainer container)
        {

            container.Width(280).Column(col =>
            {
                // Ara Toplam
                col.Item().Row(row =>
                {
                    row.RelativeItem().Text("Ara Toplam");
                    row.ConstantItem(100).AlignRight().Text(Model.TotalSubtotal.ToString("C", Tr));
                });

                // İskonto (Sadece varsa göster)
                if (Model.TotalDiscountAmount > 0)
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("İskonto").FontColor(Colors.Red.Medium);
                        row.ConstantItem(100).AlignRight().Text("-" + Model.TotalDiscountAmount.ToString("C", Tr)).FontColor(Colors.Red.Medium);
                    });

                    col.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Row(row =>
                    {
                        row.RelativeItem().Text("Net Toplam (KDV Matrahı)").Bold();
                        row.ConstantItem(100).AlignRight().Text(Model.TotalNetTotal.ToString("C", Tr)).Bold();
                    });
                }

                // KDV (oran bazında)
                foreach (var vat in ProposalCalculator.GetVatBreakdown(Model))
                {
                    col.Item().PaddingTop(5).Row(row =>
                    {
                        row.RelativeItem().Text($"KDV %{vat.Rate.ToString("0.##", Tr)} (matrah {vat.TaxBase.ToString("C", Tr)})");
                        row.ConstantItem(100).AlignRight().Text(vat.VatAmount.ToString("C", Tr));
                    });
                }

                // Genel Toplam
                col.Item().PaddingTop(5).BorderTop(2).BorderColor(Colors.Black).Row(row =>
                {
                    row.RelativeItem().Text("Genel Toplam").Bold().FontSize(14);
                    row.ConstantItem(100).AlignRight().Text(Model.TotalGrandTotal.ToString("C", Tr)).Bold().FontSize(14);
                });
            });
        }

        // NOTLAR BÖLÜMÜ
        void ComposeNotes(IContainer container)
        {
            container.Background(Colors.Grey.Lighten4).Padding(10).Column(col =>
            {
                col.Item().Text("Ek Notlar ve Şartlar").SemiBold();
                col.Item().Text(Model.Notes ?? "");
            });
        }

        // İMZA BÖLÜMÜ
        void ComposeSignature(IContainer container)
        {
            container.Row(row =>
            {
                // Banka Bilgileri (Varsa)
                if (!string.IsNullOrWhiteSpace(User.CompanyIBAN))
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("Banka Bilgileri").SemiBold();
                        col.Item().Text(User.CompanyName ?? "");
                        col.Item().Text($"IBAN: {User.CompanyIBAN}");
                    });
                }
                else
                {
                    row.RelativeItem(); // Boşluk
                }

                // İmza Alanı (Yetkili)
                row.RelativeItem().Column(col =>
                {
                    col.Item().AlignCenter().Text("Saygılarımızla,");
                    col.Item().PaddingTop(15).AlignCenter().Text(User.CompanyName ?? "Firma Kaşesi");
                    col.Item().PaddingTop(25).AlignCenter().Text("_________________________");
                    col.Item().AlignCenter().Text(User.ContactFullName ?? "Yetkili Adı Soyadı");
                    col.Item().AlignCenter().Text(User.ContactTitle ?? "Yetkili Unvanı");
                });
            });
        }

        // FOOTER (Alt Bilgi)
        void ComposeFooter(IContainer container)
        {
            container.BorderTop(1).BorderColor(Colors.Grey.Lighten2).AlignCenter().Row(row =>
            {
                row.RelativeItem().Text(User.CompanyName ?? "Firma");
                row.RelativeItem().AlignRight().Text(text =>
                {
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        }
    }
}