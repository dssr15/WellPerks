namespace WellPerks.Models
{
    public class LeaderboardRow
    {
        public string Department { get; set; } = "";
        public int Members { get; set; }
        public int TotalPoints { get; set; }
        public int PointsPerMember => Members == 0 ? 0 : TotalPoints / Members;
    }
}