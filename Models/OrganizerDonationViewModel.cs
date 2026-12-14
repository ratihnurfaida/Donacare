namespace Donacare.Models
{
    public class OrganizerDonationViewModel
    {
        public int DonationId { get; set; }
        public string DonorName { get; set; } = string.Empty;
        public string CampaignTitle { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime DonationDate { get; set; }
        public string DonationStatus { get; set; } = string.Empty;
        public string? PaymentVerificationStatus { get; set; }
    }
}
