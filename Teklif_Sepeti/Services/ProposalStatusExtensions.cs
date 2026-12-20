using Teklif_Sepeti.Models;

namespace Teklif_Sepeti.Services
{
    public static class ProposalStatusExtensions
    {
        public static string ToDisplayName(this ProposalStatus status) => status switch
        {
            ProposalStatus.Draft => "Taslak",
            ProposalStatus.Sent => "Gönderildi",
            ProposalStatus.Accepted => "Kabul Edildi",
            ProposalStatus.Rejected => "Reddedildi",
            _ => status.ToString()
        };

        public static string ToBadgeClass(this ProposalStatus status) => status switch
        {
            ProposalStatus.Draft => "bg-secondary",
            ProposalStatus.Sent => "bg-primary",
            ProposalStatus.Accepted => "bg-success",
            ProposalStatus.Rejected => "bg-danger",
            _ => "bg-light text-dark"
        };

        /// <summary>Duruma göre rozet metni; süresi geçmiş teklifler ayrıca işaretlenir.</summary>
        public static (string Text, string Css) Badge(this Proposal proposal) =>
            proposal.IsExpired
                ? ($"{proposal.Status.ToDisplayName()} · Süresi Doldu", "bg-warning text-dark")
                : (proposal.Status.ToDisplayName(), proposal.Status.ToBadgeClass());
    }
}
