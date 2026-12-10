namespace WellPerks.Models
{
    public static class WeekHelper
    {
        public static DateTime StartOfWeek(DateTime d)
        {
            var diff = (7 + (int)d.DayOfWeek - (int)DayOfWeek.Monday) % 7;
            return d.Date.AddDays(-diff);
        }
    }
}