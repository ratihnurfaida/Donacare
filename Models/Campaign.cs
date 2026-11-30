using System;
using Donacare.Models.PBO;

namespace Donacare.Models
{
    public class Campaign : BaseEntity
    {
        public int OrganizationId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal TargetAmount { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string CampaignStatus { get; set; } = "Pending"; // Pending, Approved, Rejected, Closed
        public int? ApprovedBy { get; set; }

        public Organization? Organization { get; set; }
    }
}