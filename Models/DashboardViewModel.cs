namespace WellPerks.Models
{
    public class DashboardViewModel
    {
        public string Name { get; set; } = "";
        public int Points { get; set; }
        public List<Challenge> ActiveChallenges { get; set; } = new();

        public int LifetimePoints { get; set; }
        public string LevelName { get; set; } = "Starter";
        public int LevelPercent { get; set; }
        public int? PointsToNext { get; set; }
        public string? NextLevelName { get; set; }
        public string? Department { get; set; }
        public int? DepartmentRank { get; set; }
        public int DepartmentCount { get; set; }
        public List<Achievement> Achievements { get; set; } = new();
        public int CurrentStreak { get; set; }

        // ChallengeId -> total approved amount
        public Dictionary<int, int> Progress { get; set; } = new();
        public bool CheckedInThisWeek { get; set; }
    }
}