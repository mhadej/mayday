using System.ComponentModel.DataAnnotations;

namespace Mayday.Models;

public class KanbanTicketHistoryEntry
{
    public int Id { get; set; }

    public int KanbanCardId { get; set; }
    public KanbanCard KanbanCard { get; set; } = null!;

    public int? ServiceTicketId { get; set; }
    public ServiceTicket? ServiceTicket { get; set; }

    [Required]
    [MaxLength(32)]
    public string ActionType { get; set; } = string.Empty;

    [MaxLength(120)]
    public string? FromBoardName { get; set; }

    [Required]
    [MaxLength(120)]
    public string ToBoardName { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Author { get; set; } = string.Empty;

    [MaxLength(180)]
    public string CardTitleSnapshot { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
