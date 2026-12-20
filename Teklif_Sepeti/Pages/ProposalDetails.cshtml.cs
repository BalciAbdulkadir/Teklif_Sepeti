using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using Teklif_Sepeti.Data;
using Teklif_Sepeti.Documents;
using Teklif_Sepeti.Models;
using Teklif_Sepeti.Services;

namespace Teklif_Sepeti.Pages
{
    [Authorize]
    public class ProposalDetailsModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ProposalMailer _mailer;
        private readonly ILogger<ProposalDetailsModel> _logger;

        public ProposalDetailsModel(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ProposalMailer mailer,
            ILogger<ProposalDetailsModel> logger)
        {
            _context = context;
            _userManager = userManager;
            _mailer = mailer;
            _logger = logger;
        }

        public Proposal Proposal { get; set; } = null!;

        public IReadOnlyList<VatLine> VatBreakdown { get; set; } = Array.Empty<VatLine>();

        [TempData]
        public string? StatusMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        // Yalnızca giriş yapan kullanıcıya ait teklifi getirir; başkasınınki için null döner
        private Task<Proposal?> FindOwnAsync(int id) =>
            _context.Proposals
                .Include(p => p.Items)
                .FirstOrDefaultAsync(p => p.Id == id && p.ApplicationUserId == _userManager.GetUserId(User));

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var proposal = await FindOwnAsync(id.Value);
            if (proposal == null)
            {
                return NotFound();
            }

            Proposal = proposal;
            VatBreakdown = ProposalCalculator.GetVatBreakdown(Proposal);
            return Page();
        }

        public async Task<IActionResult> OnPostDownloadPdfAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var proposal = await FindOwnAsync(id);
            if (proposal == null)
            {
                return NotFound();
            }

            var pdfBytes = new ProposalDocument(proposal, user).GeneratePdf();
            return File(pdfBytes, "application/pdf", $"Teklif-{proposal.ProposalNumber ?? proposal.Id.ToString()}.pdf");
        }

        // Teklifin kopyasını yeni numarayla taslak olarak oluşturur ve düzenleme sayfasına gider
        public async Task<IActionResult> OnPostDuplicateAsync(int id)
        {
            var proposal = await FindOwnAsync(id);
            if (proposal == null)
            {
                return NotFound();
            }

            var today = DateTime.Today;
            var copy = new Proposal
            {
                ApplicationUserId = proposal.ApplicationUserId,
                CustomerName = proposal.CustomerName,
                CustomerEmail = proposal.CustomerEmail,
                CustomerAddress = proposal.CustomerAddress,
                Notes = proposal.Notes,
                DiscountType = proposal.DiscountType,
                DiscountValue = proposal.DiscountValue,
                IssueDate = today,
                ExpiryDate = today.AddDays(Math.Max(1, (proposal.ExpiryDate.Date - proposal.IssueDate.Date).Days)),
                Status = ProposalStatus.Draft,
                Items = proposal.Items.Select(i => new ProductService
                {
                    Name = i.Name,
                    Quantity = i.Quantity,
                    Unit = i.Unit,
                    UnitPrice = i.UnitPrice,
                    VATRate = i.VATRate
                }).ToList()
            };

            ProposalCalculator.Calculate(copy);
            copy.ProposalNumber = await ProposalNumberGenerator.NextAsync(_context, copy.ApplicationUserId, today);

            _context.Proposals.Add(copy);
            await _context.SaveChangesAsync();

            StatusMessage = $"{proposal.ProposalNumber} kopyalandı. Yeni teklif: {copy.ProposalNumber}";
            return RedirectToPage("/EditProposal", new { id = copy.Id });
        }

        public async Task<IActionResult> OnPostSetStatusAsync(int id, ProposalStatus status)
        {
            var proposal = await FindOwnAsync(id);
            if (proposal == null)
            {
                return NotFound();
            }

            if (!Enum.IsDefined(status))
            {
                return BadRequest();
            }

            proposal.Status = status;
            if (status == ProposalStatus.Sent && proposal.SentDate == null)
            {
                proposal.SentDate = DateTime.Now;
            }
            proposal.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            StatusMessage = $"Teklif durumu '{status.ToDisplayName()}' olarak güncellendi.";
            return RedirectToPage(new { id });
        }

        public async Task<IActionResult> OnPostSendEmailAsync(int id, string? message)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var proposal = await FindOwnAsync(id);
            if (proposal == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(proposal.CustomerEmail))
            {
                ErrorMessage = "Teklifte müşteri e-posta adresi yok. Önce teklifi düzenleyip e-posta ekleyin.";
                return RedirectToPage(new { id });
            }

            try
            {
                await _mailer.SendAsync(proposal, user, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Teklif {ProposalId} e-postayla gönderilemedi", proposal.Id);
                ErrorMessage = "E-posta gönderilemedi. SMTP ayarlarını kontrol edip tekrar deneyin.";
                return RedirectToPage(new { id });
            }

            if (proposal.Status == ProposalStatus.Draft)
            {
                proposal.Status = ProposalStatus.Sent;
            }
            proposal.SentDate = DateTime.Now;
            proposal.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            StatusMessage = $"Teklif {proposal.CustomerEmail} adresine gönderildi.";
            return RedirectToPage(new { id });
        }
    }
}
