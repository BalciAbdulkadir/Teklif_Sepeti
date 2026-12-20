using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Teklif_Sepeti.Data;
using Teklif_Sepeti.Models;

namespace Teklif_Sepeti.Pages
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public IndexModel(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public ApplicationUser CurrentUser { get; set; } = null!;

        public Dictionary<ProposalStatus, int> CountsByStatus { get; set; } = new();
        public decimal AcceptedTotal { get; set; }
        public int ExpiredCount { get; set; }
        public IList<Proposal> Recent { get; set; } = new List<Proposal>();

        public bool ProfileIncomplete =>
            string.IsNullOrWhiteSpace(CurrentUser.CompanyName) ||
            string.IsNullOrWhiteSpace(CurrentUser.CompanyAddress) ||
            string.IsNullOrWhiteSpace(CurrentUser.CompanyTaxNumber);

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            CurrentUser = user;
            var mine = _context.Proposals.Where(p => p.ApplicationUserId == user.Id);

            CountsByStatus = await mine
                .GroupBy(p => p.Status)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            // SQLite decimal'i TEXT sakladığı için toplamı bellekte alıyoruz
            AcceptedTotal = (await mine
                .Where(p => p.Status == ProposalStatus.Accepted)
                .Select(p => p.TotalGrandTotal)
                .ToListAsync()).Sum();

            var today = DateTime.Today;
            ExpiredCount = await mine.CountAsync(p =>
                (p.Status == ProposalStatus.Draft || p.Status == ProposalStatus.Sent) && p.ExpiryDate < today);

            Recent = await mine.OrderByDescending(p => p.Id).Take(5).ToListAsync();
            return Page();
        }
    }
}
