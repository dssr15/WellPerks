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
    }
}
