namespace WellPerks.Models
{
    public class WeekPoint { public DateTime Week { get; set; } public int Count { get; set; } public double? Mood { get; set; } }
    public class DeptMood { public string Department { get; set; } = ""; public int Responses { get; set; } public double Mood { get; set; } public double Stress { get; set; } }

    public class WellbeingViewModel
    {
        public int MinGroup { get; set; }
        public int Employees { get; set; }
        public int RespondedThisWeek { get; set; }
        public int ResponseRate { get; set; }
        public double? MoodThisWeek { get; set; }
        public double? MoodLastWeek { get; set; }
        public double? StressThisWeek { get; set; }
        public int HiddenDepartments { get; set; }
        public int[] MoodCounts { get; set; } = new int[5];
        public List<WeekPoint> Trend { get; set; } = new();
        public List<KeyValuePair<string, int>> Factors { get; set; } = new();
        public List<DeptMood> Departments { get; set; } = new();
    }
}