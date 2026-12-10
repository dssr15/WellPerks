using System.ComponentModel.DataAnnotations;

namespace WellPerks.Models
{
    public class Redemption
    {
    public int Id { get; set; }
        public string UserId { get; set; } = "";
        public int PerkId { get; set; }
        public Perks? Perk { get; set; }
        public DateTime Date { get; set; }
        public int PointsSpent { get; set; }
        [MaxLength(20)]
        public string Code { get; set; } = "";
        [MaxLength(20)]
        public string Status { get; set; } = "Ready";   // Ready or Used
        public DateTime? UsedDate { get; set; }
    }
}
