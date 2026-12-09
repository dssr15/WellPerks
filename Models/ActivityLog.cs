namespace WellPerks.Models
{
    public class ActivityLog
    {
        public int Id { get; set; }
        public string UserId { get; set; } = "";
        public int ChallengeId { get; set; }
        public Challenge? Challenge { get; set; }
        public DateTime Date { get; set; }
        public int Amount { get; set; }          // e.g. steps, minutes, glasses
        public int PointsEarned { get; set; }    // stays 0 until approved

        public string Status { get; set; } = "Pending";   // Pending, Approved, Rejected
        public string? Notes { get; set; }                // employee's proof or description
        public string? AdminComment { get; set; }         // admin's reason
        public DateTime? ReviewedDate { get; set; }
        public string? ProofFileName { get; set; }
    }
}