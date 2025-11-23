using EmployeePortal.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace EmployeePortal.Models
{
    public class Employee
    {
        public int Id { get; set; }
        [Required, StringLength(20)]
        public string EmpCode { get; set; } = string.Empty;
        [Required, StringLength(120)]
        public string FullName { get; set; } = string.Empty;
        [EmailAddress]
        public string? Email { get; set; }
        [DataType(DataType.Date)]
        public DateTime DateOfJoining { get; set; } = DateTime.UtcNow.Date; public int DepartmentId { get; set; }
        public Department? Department { get; set; }
        [StringLength(120)]
        public string? Manager { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal? Salary { get; set; }
        public string? ApplicationUserId { get; set; }
    }
}