namespace Mayday.Models;

public class DashboardSnapshot
{
    public int AllTickets { get; set; }
    public int RequireDiagnosis { get; set; }
    public int ReadyForPickup { get; set; }
    public int ClosedTickets { get; set; }
    public List<ServiceTicket> VisibleTickets { get; set; } = [];
}
