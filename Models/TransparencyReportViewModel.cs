namespace Donacare.Models
{
    public class TransparencyReportViewModel
    {
        public decimal TotalCollected { get; set; }
        public decimal TotalDisbursed { get; set; }
        public List<CampaignFinancialSummary> Campaigns { get; set; } = new();
    }

    public class CampaignFinancialSummary
    {
        public int CampaignId { get; set; }
        public string CampaignTitle { get; set; } = string.Empty;
        public decimal Collected { get; set; }
        public decimal Disbursed { get; set; }
        public List<TransparencyDonation> Donations { get; set; } = new();
    }

    public class TransparencyDonation
    {
        public string DonorInitials { get; set; } = "Anonim";
        public decimal Amount { get; set; }
        public DateTime DonationDate { get; set; }
    }
}
