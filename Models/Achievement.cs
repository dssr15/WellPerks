namespace WellPerks.Models
{
    public class Achievement
    {
        public int Id { get; set; }
        public string UserId { get; set; } = "";
        public string Code { get; set; } = "";
        public string Title { get; set; } = "";
        public int Points { get; set; }
        public DateTime AwardedDate { get; set; }
    }
}