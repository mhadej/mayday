using System.ComponentModel.DataAnnotations;

namespace Mayday.Models;

public class Customer
{
    public int Id { get; set; }

    [Required]
    [MaxLength(32)]
    public string PhoneNumber { get; set; } = string.Empty;

    [MaxLength(120)]
    public string? Email { get; set; }

    [Required]
    [MaxLength(256)]
    public string PortalPassword { get; set; } = string.Empty;

    public ICollection<ServiceTicket> Tickets { get; set; } = new List<ServiceTicket>();
}
