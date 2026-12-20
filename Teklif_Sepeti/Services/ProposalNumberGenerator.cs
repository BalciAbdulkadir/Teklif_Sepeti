using Microsoft.EntityFrameworkCore;
using Teklif_Sepeti.Data;

namespace Teklif_Sepeti.Services
{
    /// <summary>
    /// Kullanıcı bazında yıllık sıralı teklif numarası üretir: TKLF-2026-0001, TKLF-2026-0002 ...
    /// (Eskiden dakika bazlıydı; aynı dakikada açılan iki teklif aynı numarayı alıyordu.)
    /// </summary>
    public static class ProposalNumberGenerator
    {
        public static async Task<string> NextAsync(ApplicationDbContext context, string userId, DateTime date)
        {
            var prefix = $"TKLF-{date:yyyy}-";

            var existing = await context.Proposals
                .Where(p => p.ApplicationUserId == userId && p.ProposalNumber != null && p.ProposalNumber.StartsWith(prefix))
                .Select(p => p.ProposalNumber!)
                .ToListAsync();

            var max = existing
                .Select(n => int.TryParse(n.AsSpan(prefix.Length), out var seq) ? seq : 0)
                .DefaultIfEmpty(0)
                .Max();

            return $"{prefix}{max + 1:0000}";
        }
    }
}
