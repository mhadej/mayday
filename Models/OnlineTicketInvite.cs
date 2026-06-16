using System.ComponentModel.DataAnnotations;

namespace Mayday.Models;

public class OnlineTicketInvite
{
    public int Id { get; set; }

    public Guid Token { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(120)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(120)]
    public string CreatedBy { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime ExpiresAt { get; set; } = DateTime.Now.AddDays(7);
    public DateTime? UsedAt { get; set; }
    public int? CreatedTicketId { get; set; }
    public ServiceTicket? CreatedTicket { get; set; }

    public bool IsActive => UsedAt is null && ExpiresAt >= DateTime.Now;
}
