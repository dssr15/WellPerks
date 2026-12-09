namespace WellPerks.Models
{
    public class Enrollment
    {
        public int Id { get; set; }
        public string UserId { get; set; } = "";
        public int ChallengeId { get; set; }
        public Challenge? Challenge { get; set; }
        public DateTime JoinedDate { get; set; }
    }
}