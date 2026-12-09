using System.ComponentModel.DataAnnotations;

namespace WellPerks.Models
{
    public class EmployeeRow
    {
        public string Id { get; set; } = "";
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? Department { get; set; }
        public int PointsBalance { get; set; }
        public int LifetimePoints { get; set; }
        public int Joined { get; set; }
        public DateTime? LastActive { get; set; }
        public bool IsLocked { get; set; }
    }

    public class EmployeeEditViewModel
    {
        public string Id { get; set; } = "";
        public string? Email { get; set; }
        public bool IsLocked { get; set; }
        public int PointsBalance { get; set; }

        [StringLength(100)]
        [Display(Name = "Full name")]
        public string? FullName { get; set; }

        public string? Department { get; set; }

        [Phone]
        [Display(Name = "Phone number")]
        public string? PhoneNumber { get; set; }
    }

    public class ProfileViewModel
    {
        public string? Email { get; set; }
        public string? Department { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = "";

        [Phone]
        [Display(Name = "Phone number")]
        public string? PhoneNumber { get; set; }
    }
}