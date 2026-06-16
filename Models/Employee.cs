using System.ComponentModel.DataAnnotations;

namespace Mayday.Models;

public class Employee
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Login { get; set; } = string.Empty;

    [Required]
    [MaxLength(256)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    public string DisplayName { get; set; } = string.Empty;

    public bool IsAdmin { get; set; }

    public ICollection<ServiceTicket> OwnedTickets { get; set; } = new List<ServiceTicket>();
}
