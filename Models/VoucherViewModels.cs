namespace WellPerks.Models
{
    public class VoucherRow
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public string PerkName { get; set; } = "";
        public string Employee { get; set; } = "";
        public string? Department { get; set; }
        public DateTime Date { get; set; }
        public bool IsUsed { get; set; }
        public DateTime? UsedDate { get; set; }
    }

    public class VoucherListViewModel
    {
        public int Total { get; set; }
        public int Ready { get; set; }
        public int Used { get; set; }
        public int Old { get; set; }

        public string? Q { get; set; }
        public string? Status { get; set; }
        public int? PerkId { get; set; }

        public int Page { get; set; }
        public int Pages { get; set; }
        public int Matches { get; set; }

        public List<VoucherRow> Rows { get; set; } = new();
        public List<Perks> Perks { get; set; } = new();
    }
}