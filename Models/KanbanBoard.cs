using System.ComponentModel.DataAnnotations;

namespace Mayday.Models;

public class KanbanBoard
{
    public int Id { get; set; }

    [Required]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    public bool IsEmployeeBoard { get; set; }
    public int? OwnerEmployeeId { get; set; }
    public Employee? OwnerEmployee { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<KanbanCard> Cards { get; set; } = new List<KanbanCard>();
}
