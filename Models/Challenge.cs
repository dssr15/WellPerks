namespace WellPerks.Models
{
    public class Challenge
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int RewardPoints { get; set; }
        public int TargetAmount { get; set; }
        public string Unit { get; set; } = "";   // e.g. steps, minutes, glasses
        public string Category { get; set; } = "General";
        public bool IsTeam { get; set; }
    }
}
