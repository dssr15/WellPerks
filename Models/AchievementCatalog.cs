namespace WellPerks.Models
{
    public record BadgeDef(string Code, string Title, string Description, int Points);

    public static class AchievementCatalog
    {
        public static readonly BadgeDef[] All =
        {
            new("FIRST_STEP",     "First Step",     "Get your first entry approved", 10),
            new("STREAK_3",       "3-Day Streak",   "Log activity 3 days in a row", 25),
            new("STREAK_7",       "7-Day Streak",   "Log activity 7 days in a row", 75),
            new("STREAK_14",      "14-Day Streak",  "Log activity 14 days in a row", 150),
            new("CHALLENGE_DONE", "Finisher",       "Complete your first challenge", 50),
            new("TEAM_PLAYER",    "Team Player",    "Help your department reach a team goal", 50),
            new("TREAT_YOURSELF", "Treat Yourself", "Redeem your first perk", 10),
            new("FIRST_CHECKIN", "Self-Aware", "Complete your first weekly check-in", 15),
        };

        public static BadgeDef? Find(string code) => All.FirstOrDefault(b => b.Code == code);
    }
}