namespace Mayday.Services;

public record KanbanRealtimeMessage(string EventType, int? BoardId = null, int? CardId = null, int? ServiceTicketId = null);

public class KanbanRealtimeService
{
    public event Func<KanbanRealtimeMessage, Task>? Changed;

    public async Task PublishAsync(KanbanRealtimeMessage message)
    {
        var handlers = Changed;
        if (handlers is null)
        {
            return;
        }

        foreach (var handler in handlers.GetInvocationList().Cast<Func<KanbanRealtimeMessage, Task>>())
        {
            try
            {
                await handler(message);
            }
            catch
            {
                // Ignorujemy pojedyncze błędy subskrybentów, żeby nie blokować reszty połączeń.
            }
        }
    }
}
