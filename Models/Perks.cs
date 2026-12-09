using System.ComponentModel.DataAnnotations;

namespace WellPerks.Models
{
    public class Perks
    {
    public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";   // Fitness, Food, Travel, Learning
        public string? Description { get; set; }
        public int PointsCost { get; set; }
        [Range(0, 100000)]
        public int? Stock { get; set; }          // empty = unlimited

        public DateTime? ExpiryDate { get; set; }
    }
}
