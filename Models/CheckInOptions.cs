namespace WellPerks.Models
{
    public static class CheckInOptions
    {
        public static readonly (int Value, string Emoji, string Label)[] Moods =
        {
            (1, "😞", "Rough"), (2, "😕", "Low"), (3, "😐", "Okay"),
            (4, "🙂", "Good"), (5, "😄", "Great")
        };

        public static readonly string[] Factors =
        {
            "Workload", "Sleep", "Health", "Family", "Team", "Commute", "Money", "Nothing special"
        };
    }
}