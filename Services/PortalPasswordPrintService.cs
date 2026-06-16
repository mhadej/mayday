using System.Collections.Concurrent;

namespace Mayday.Services;

public class PortalPasswordPrintService
{
    public static readonly TimeSpan PasswordLifetime = TimeSpan.FromMinutes(15);

    private readonly ConcurrentDictionary<Guid, PortalPasswordPrintEntry> _entries = new();

    public Guid Issue(int ticketId, string password)
    {
        RemoveExpiredEntries();

        var token = Guid.NewGuid();
        _entries[token] = new PortalPasswordPrintEntry(ticketId, password, DateTimeOffset.UtcNow.Add(PasswordLifetime));
        return token;
    }

    public bool TryGetPassword(Guid token, int ticketId, out string password)
    {
        password = string.Empty;
        if (!_entries.TryGetValue(token, out var entry))
        {
            return false;
        }

        if (entry.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _entries.TryRemove(token, out _);
            return false;
        }

        if (entry.TicketId != ticketId)
        {
            return false;
        }

        password = entry.Password;
        return true;
    }

    private void RemoveExpiredEntries()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in _entries)
        {
            if (entry.Value.ExpiresAt <= now)
            {
                _entries.TryRemove(entry.Key, out _);
            }
        }
    }

    private sealed record PortalPasswordPrintEntry(int TicketId, string Password, DateTimeOffset ExpiresAt);
}
