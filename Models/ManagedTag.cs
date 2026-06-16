using System.ComponentModel.DataAnnotations;

namespace Mayday.Models;

public class ManagedTag
{
    public int Id { get; set; }

    [Required]
    [MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    public int? TicketTagValue { get; set; }
    [MaxLength(24)]
    public string AccentColor { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
    public int DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
