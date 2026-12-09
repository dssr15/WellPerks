namespace WellPerks.Models
{
    public class ParticipantRow
    {
        public string UserId { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Email { get; set; }
        public string? Department { get; set; }
        public DateTime JoinedDate { get; set; }
        public int Done { get; set; }            // approved amount so far
        public bool Completed { get; set; }
        public bool HasEntries { get; set; }     // pending or approved entries exist
    }

    public class ParticipantsViewModel
    {
        public Challenge Challenge { get; set; } = null!;
        public List<ParticipantRow> Enrolled { get; set; } = new();
        public List<ApplicationUser> Available { get; set; } = new();
        public bool Ended { get; set; }
    }
}