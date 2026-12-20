using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Teklif_Sepeti.Data;
using Teklif_Sepeti.Models;
using Teklif_Sepeti.Services;

namespace Teklif_Sepeti.Pages
{
    [Authorize]
    public class EditProposalModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public EditProposalModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [BindProperty]
        public Proposal Proposal { get; set; } = new();

        public string? ProposalNumber { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var userId = _userManager.GetUserId(User);
            var proposal = await _context.Proposals
                .Include(p => p.Items)
                .FirstOrDefaultAsync(p => p.Id == id && p.ApplicationUserId == userId);

            if (proposal == null)
            {
                return NotFound();
            }

            Proposal = proposal;
            ProposalNumber = proposal.ProposalNumber;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id)
        {
            var userId = _userManager.GetUserId(User);
            var existing = await _context.Proposals
                .Include(p => p.Items)
                .FirstOrDefaultAsync(p => p.Id == id && p.ApplicationUserId == userId);

            if (existing == null)
            {
                return NotFound();
            }

            ProposalNumber = existing.ProposalNumber;

            // Düzenlenme tarihi değişmez; geçerlilik tarihi ona göre kontrol edilir
            Proposal.IssueDate = existing.IssueDate;
            if (Proposal.ExpiryDate.Date < existing.IssueDate.Date)
            {
                ModelState.AddModelError("Proposal.ExpiryDate", "Geçerlilik tarihi düzenlenme tarihinden önce olamaz.");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            existing.CustomerName = Proposal.CustomerName;
            existing.CustomerEmail = Proposal.CustomerEmail;
            existing.CustomerAddress = Proposal.CustomerAddress;
            existing.ExpiryDate = Proposal.ExpiryDate;
            existing.Notes = Proposal.Notes;
            existing.DiscountType = Proposal.DiscountType;
            existing.DiscountValue = Proposal.DiscountValue;
            existing.UpdatedAt = DateTime.Now;

            // Kalemleri tamamen yenile
            _context.ProductServices.RemoveRange(existing.Items);
            existing.Items = Proposal.Items.Select(i => new ProductService
            {
                Name = i.Name,
                Quantity = i.Quantity,
                Unit = i.Unit,
                UnitPrice = i.UnitPrice,
                VATRate = i.VATRate
            }).ToList();

            ProposalCalculator.Calculate(existing);
            await _context.SaveChangesAsync();

            TempData["StatusMessage"] = "Teklif güncellendi.";
            return RedirectToPage("/ProposalDetails", new { id });
        }
    }
}
