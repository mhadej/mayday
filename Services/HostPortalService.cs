namespace Mayday.Services;

public class HostPortalService
{
    public bool UseEmployeePortal(string host)
    {
        var normalized = host.ToLowerInvariant();
        return normalized.StartsWith("serwis.") || normalized.Contains("staff") || normalized.Contains("admin");
    }
}
