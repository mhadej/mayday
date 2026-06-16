namespace Mayday.Models;

public class NotificationLog
{
    public int Id { get; set; }
    public int ServiceTicketId { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string Recipient { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
