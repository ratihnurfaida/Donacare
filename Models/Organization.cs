using Donacare.Models.PBO;

namespace Donacare.Models
{
    public class Organization : BaseEntity
    {
        public int UserId { get; set; }
        public string OrganizationName { get; set; } = string.Empty;
        public string OrganizationType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? DocumentPath { get; set; }
        public string VerificationStatus { get; set; } = "Pending"; // Pending, Verified, Rejected
        public int? VerifiedBy { get; set; }

        public PenggunaPBO? User { get; set; }
    }
}