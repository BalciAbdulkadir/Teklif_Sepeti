using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using System.Threading.Tasks;
using Teklif_Sepeti.Data;
using Teklif_Sepeti.Models;
using Teklif_Sepeti.Documents;
using Teklif_Sepeti.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using System.Linq;

namespace Teklif_Sepeti.Pages
{
    [Authorize]
    public class ProposalDetailsModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProposalDetailsModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // BU ÇOK ÖNEMLİ
        // [BindProperty] DEĞİL. Bu özellik sadece sayfa yüklendiğinde (GET) doldurulacak.
        public Proposal Proposal { get; set; } = null!;

        public IReadOnlyList<VatLine> VatBreakdown { get; set; } = Array.Empty<VatLine>();

        [TempData]
        public string? StatusMessage { get; set; }

        // "Detaylar" butonuna basınca (GET) çalışır
        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            // Sadece bu kullanıcıya aitse ve ID eşleşiyorsa getir
            Proposal = await _context.Proposals
                                     .Include(p => p.Items)
                                     .FirstOrDefaultAsync(p => p.Id == id && p.ApplicationUserId == user.Id);

            if (Proposal == null)
            {
                // Teklif yoksa veya başkasına aitse, 404 döndür.
                // Sayfayı ASLA yüklemeye çalışma. NullReference hatası burada engellendi.
                return NotFound();
            }

            VatBreakdown = ProposalCalculator.GetVatBreakdown(Proposal);
            return Page();
        }

        // "PDF İndir" butonu (POST) çalışır
        public async Task<IActionResult> OnPostDownloadPdfAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var proposal = await _context.Proposals
                                         .Include(p => p.Items)
                                         .FirstOrDefaultAsync(p => p.Id == id && p.ApplicationUserId == user.Id);

            if (proposal == null)
            {
                return NotFound(); // Başkasının teklifini indiremesin
            }

            // Bu metot ASLA 'Page()' döndürmez.
            // Sadece PDF dosyasını oluşturur ve indirir.
            var document = new ProposalDocument(proposal, user);
            byte[] pdfBytes = document.GeneratePdf();
            return File(pdfBytes, "application/pdf", $"Teklif-{proposal.ProposalNumber ?? proposal.Id.ToString()}.pdf");
        }
    }
}