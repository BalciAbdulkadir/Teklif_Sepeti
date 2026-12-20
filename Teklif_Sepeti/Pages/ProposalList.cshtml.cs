using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Teklif_Sepeti.Data;
using Teklif_Sepeti.Models;
using Microsoft.AspNetCore.Identity;

namespace Teklif_Sepeti.Pages
{
    [Authorize]
    public class ProposalListModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProposalListModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public const int PageSize = 10;

        public IList<Proposal> Proposals { get; set; } = new List<Proposal>();

        [TempData]
        public string? StatusMessage { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Q { get; set; }

        [BindProperty(SupportsGet = true)]
        public ProposalStatus? Status { get; set; }

        [BindProperty(SupportsGet = true, Name = "p")]
        public int PageNumber { get; set; } = 1;

        public int TotalCount { get; set; }
        public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));

        public async Task OnGetAsync()
        {
            var userId = _userManager.GetUserId(User);
            var query = _context.Proposals.Where(p => p.ApplicationUserId == userId);

            if (!string.IsNullOrWhiteSpace(Q))
            {
                var term = $"%{Q.Trim()}%";
                query = query.Where(p =>
                    EF.Functions.Like(p.CustomerName, term) ||
                    (p.ProposalNumber != null && EF.Functions.Like(p.ProposalNumber, term)) ||
                    (p.CustomerEmail != null && EF.Functions.Like(p.CustomerEmail, term)));
            }

            if (Status != null)
            {
                query = query.Where(p => p.Status == Status);
            }

            TotalCount = await query.CountAsync();
            PageNumber = Math.Clamp(PageNumber, 1, TotalPages);

            Proposals = await query
                .OrderByDescending(p => p.IssueDate)
                .ThenByDescending(p => p.Id)
                .Skip((PageNumber - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();
        }

        // Teklif formundaki müşteri otomatik tamamlama için daha önce teklif verilen müşteriler
        public async Task<IActionResult> OnGetCustomersAsync()
        {
            var userId = _userManager.GetUserId(User);
            var customers = await _context.Proposals
                .Where(p => p.ApplicationUserId == userId)
                .OrderByDescending(p => p.Id)
                .Select(p => new { name = p.CustomerName, email = p.CustomerEmail, address = p.CustomerAddress })
                .Take(500)
                .ToListAsync();

            var distinct = customers
                .GroupBy(c => c.name.Trim(), StringComparer.CurrentCultureIgnoreCase)
                .Select(g => g.First())
                .OrderBy(c => c.name, StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), true))
                .ToList();

            return new JsonResult(distinct);
        }

        // "SİL" BUTONU ÇALIŞINCA (POST)
        public async Task<IActionResult> OnPostDeleteAsync(int? id)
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

            // Sadece bu kullanıcıya aitse ve ID eşleşiyorsa bul
            var proposal = await _context.Proposals
                                 .FirstOrDefaultAsync(p => p.Id == id && p.ApplicationUserId == user.Id);

            if (proposal != null)
            {
                // Kalemler veritabanında cascade ile birlikte silinir
                _context.Proposals.Remove(proposal);

                await _context.SaveChangesAsync();
                StatusMessage = "Teklif başarıyla silindi.";
            }
            else
            {
                StatusMessage = "Hata: Teklif bulunamadı veya silme yetkiniz yok.";
            }

            // Sayfayı yeniden yükle
            return RedirectToPage(new { q = Q, status = Status, p = PageNumber });
        }
    }
}