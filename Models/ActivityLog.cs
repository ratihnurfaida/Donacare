using Donacare.Models.PBO;

namespace Donacare.Models
{
    public class ActivityLog : BaseEntity
    {
        public int UserId { get; set; }
        public string Activity { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public PenggunaPBO? User { get; set; }
    }
}