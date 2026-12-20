using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Teklif_Sepeti.Data;
using Teklif_Sepeti.Models;
using Teklif_Sepeti.Services;

namespace Teklif_Sepeti.Pages
{
    [Authorize]
    public class CreateProposalModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CreateProposalModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [BindProperty]
        public Proposal Proposal { get; set; } = new();

        public void OnGet()
        {
            Proposal = new Proposal
            {
                IssueDate = DateTime.Today,
                ExpiryDate = DateTime.Today.AddDays(15),
                Items = new List<ProductService> { new() },
                DiscountValue = 0
            };
        }

        public async Task<IActionResult> OnPostAsync()
        {
            // Düzenlenme tarihi her zaman bugündür; doğrulama da buna göre yapılsın
            Proposal.IssueDate = DateTime.Today;
            if (Proposal.ExpiryDate.Date < Proposal.IssueDate)
            {
                ModelState.AddModelError("Proposal.ExpiryDate", "Geçerlilik tarihi bugünden önce olamaz.");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            Proposal.ApplicationUserId = user.Id;
            ProposalCalculator.Calculate(Proposal);
            Proposal.ProposalNumber = await ProposalNumberGenerator.NextAsync(_context, user.Id, Proposal.IssueDate);

            _context.Proposals.Add(Proposal);
            await _context.SaveChangesAsync();

            TempData["StatusMessage"] = $"{Proposal.ProposalNumber} numaralı teklif kaydedildi.";
            return RedirectToPage("/ProposalDetails", new { id = Proposal.Id });
        }
    }
}
