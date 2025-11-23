using System.ComponentModel.DataAnnotations;

namespace EmployeePortal.Models
{
    public enum LeaveStatus { Pending, Approved, Rejected }

    public class LeaveRequest
    {
        public int Id { get; set; }
        [Required]
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; }
        [Required, StringLength(300)]
        public string Reason { get; set; } = string.Empty;
        public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
        public DateTime RequestedOn { get; set; } = DateTime.UtcNow;
        public string? ReviewedBy { get; set; }
    }
}
