namespace WellPerks.Models
{
    public class AdminDashboardViewModel
    {
        public int TotalEmployees { get; set; }
        public int Participants { get; set; }
        public int ParticipationRate { get; set; }
        public int PointsIssued { get; set; }
        public int PointsRedeemed { get; set; }
        public double AverageMood { get; set; }

        public int PendingCount { get; set; }
        public int UnassignedEmployees { get; set; }
        public List<ActivityLog> RecentPending { get; set; } = new();
        public List<ChallengeStat> ChallengeStats { get; set; } = new();
        public List<PerkStat> TopPerks { get; set; } = new();
    }

    public class ChallengeStat
    {
        public string Name { get; set; } = "";
        public int Enrolled { get; set; }
        public int Completed { get; set; }
    }

    public class PerkStat
    {
        public string Name { get; set; } = "";
        public int Count { get; set; }
    }
}