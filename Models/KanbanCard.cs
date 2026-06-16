using System.ComponentModel.DataAnnotations;

namespace Mayday.Models;

public class KanbanCard
{
    public int Id { get; set; }

    public int KanbanBoardId { get; set; }
    public KanbanBoard KanbanBoard { get; set; } = null!;

    [Required]
    [MaxLength(180)]
    public string Title { get; set; } = string.Empty;

    public KanbanColumn Column { get; set; } = KanbanColumn.ToDo;

    public int? ServiceTicketId { get; set; }
    public ServiceTicket? ServiceTicket { get; set; }

    public int? LinkedServiceTicketId { get; set; }
    public ServiceTicket? LinkedServiceTicket { get; set; }

    [MaxLength(24)]
    public string AccentColor { get; set; } = string.Empty;

    [MaxLength(32)]
    public string? LinkedTicketCodeSnapshot { get; set; }

    public bool IsTitleCustomized { get; set; }

    [MaxLength(120)]
    public string CreatedBy { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public ICollection<KanbanTicketHistoryEntry> HistoryEntries { get; set; } = new List<KanbanTicketHistoryEntry>();
}
