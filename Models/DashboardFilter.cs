namespace Mayday.Models;

public class DashboardFilter
{
    public string SearchText { get; set; } = string.Empty;
    public bool SearchInNotes { get; set; }
    public bool IncludeClosed { get; set; }
    public DateTime? ReceivedDateFrom { get; set; }
    public DateTime? ReceivedDateTo { get; set; }
    public DateTime? ClosedDateFrom { get; set; }
    public DateTime? ClosedDateTo { get; set; }
    public TicketTags Tags { get; set; }
    public List<string> CustomTags { get; set; } = [];
}
