using System.ComponentModel.DataAnnotations;
namespace WellPerks.Models
{
    public class WellbeingCheckIn
    {
        public int Id { get; set; }
        public string UserId { get; set; } = "";
        public DateTime Date { get; set; }
        public int Mood { get; set; }     // 1 to 5
        public int Stress { get; set; }   // 1 to 5
        public string? Comment { get; set; }
        [MaxLength(200)]
        public string? Factors { get; set; }      // e.g. "Workload,Sleep"
        public DateTime WeekStart { get; set; }   // the Monday of that week
    }
}
