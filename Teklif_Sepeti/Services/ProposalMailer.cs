using System.Net;
using QuestPDF.Fluent;
using Teklif_Sepeti.Documents;
using Teklif_Sepeti.Models;

namespace Teklif_Sepeti.Services
{
    /// <summary>Teklifi PDF eki olarak müşteriye e-postayla gönderir.</summary>
    public class ProposalMailer
    {
        private readonly EmailSender _emailSender;

        public ProposalMailer(EmailSender emailSender)
        {
            _emailSender = emailSender;
        }

        public async Task SendAsync(Proposal proposal, ApplicationUser sender, string? personalMessage)
        {
            if (string.IsNullOrWhiteSpace(proposal.CustomerEmail))
            {
                throw new InvalidOperationException("Teklifte müşteri e-posta adresi yok.");
            }

            var pdf = new ProposalDocument(proposal, sender).GeneratePdf();
            var company = sender.CompanyName ?? sender.Email ?? "Teklif Sepeti";
            var e = (string? s) => WebUtility.HtmlEncode(s ?? string.Empty);

            var body = $@"<p>Sayın {e(proposal.CustomerName)},</p>
{(string.IsNullOrWhiteSpace(personalMessage) ? "" : $"<p style=\"white-space:pre-line\">{e(personalMessage)}</p>")}
<p>{e(company)} tarafından hazırlanan <strong>{e(proposal.ProposalNumber)}</strong> numaralı fiyat teklifimiz ektedir.</p>
<p>Genel Toplam: <strong>{e(proposal.TotalGrandTotal.ToString("C2", new System.Globalization.CultureInfo("tr-TR")))}</strong><br/>
Geçerlilik Tarihi: {proposal.ExpiryDate:dd.MM.yyyy}</p>
<p>Saygılarımızla,<br/>{e(sender.ContactFullName ?? company)}</p>";

            await _emailSender.SendEmailAsync(
                proposal.CustomerEmail,
                $"{company} - Fiyat Teklifi {proposal.ProposalNumber}",
                body,
                new EmailAttachment(pdf, $"Teklif-{proposal.ProposalNumber}.pdf", "application/pdf"));
        }
    }
}
