namespace Mayday.Models;

public sealed record ManagedSystemTagDefinition(TicketTags Value, string Name, string AccentClass);

public static class ManagedTagCatalog
{
    public static IReadOnlyList<ManagedSystemTagDefinition> SystemDefinitions { get; } =
    [
        new(TicketTags.RequiresDiagnosis, "Potrzebna diagnoza", "status-blue"),
        new(TicketTags.WaitingForParts, "Czeka na części", "status-orange"),
        new(TicketTags.WaitingForDecision, "Czeka na decyzję", "status-purple"),
        new(TicketTags.NoContact, "Brak kontaktu", "status-neutral"),
        new(TicketTags.Complaint, "Reklamacja", "status-red"),
        new(TicketTags.RegularCustomer, "Stały klient", "status-violet"),
        new(TicketTags.ReadyForPickup, "Gotowe do odbioru", "status-green"),
        new(TicketTags.PickedUp, "Odebrane", "status-green")
    ];

    public static TicketTags? ResolveSystemTagByName(string name)
    {
        var definition = SystemDefinitions.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        return definition?.Value;
    }

    public static string GetAccentClass(ManagedTag tag)
    {
        var overrideClass = NormalizeAccentColor(tag.AccentColor);
        if (!string.IsNullOrWhiteSpace(overrideClass))
        {
            return overrideClass;
        }

        var definition = FindDefinition(tag);
        return definition?.AccentClass ?? "status-neutral";
    }

    public static bool IsSelected(TicketEditorModel model, ManagedTag tag)
    {
        if (TryGetSystemTag(tag, out var systemTag))
        {
            return (model.Tags & systemTag) == systemTag;
        }

        var tags = CustomTagHelper.Parse(model.CustomTags);
        return tags.Contains(tag.Name, StringComparer.OrdinalIgnoreCase);
    }

    public static bool IsSelected(DashboardFilter filter, ManagedTag tag)
    {
        if (TryGetSystemTag(tag, out var systemTag))
        {
            return (filter.Tags & systemTag) == systemTag;
        }

        return filter.CustomTags.Contains(tag.Name, StringComparer.OrdinalIgnoreCase);
    }

    public static bool IsApplied(ServiceTicket ticket, ManagedTag tag)
    {
        if (TryGetSystemTag(tag, out var systemTag))
        {
            return (ticket.Tags & systemTag) == systemTag;
        }

        var tags = CustomTagHelper.Parse(ticket.CustomTags);
        return tags.Contains(tag.Name, StringComparer.OrdinalIgnoreCase);
    }

    public static IEnumerable<ManagedTag> GetAppliedTags(ServiceTicket ticket, IEnumerable<ManagedTag> tags)
    {
        return tags.Where(tag => IsApplied(ticket, tag));
    }

    public static void Toggle(TicketEditorModel model, ManagedTag tag)
    {
        if (TryGetSystemTag(tag, out var systemTag))
        {
            model.Tags = (model.Tags & systemTag) == systemTag
                ? model.Tags & ~systemTag
                : model.Tags | systemTag;
            return;
        }

        var tags = CustomTagHelper.Parse(model.CustomTags);
        var existing = tags.FirstOrDefault(x => x.Equals(tag.Name, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            tags.Remove(existing);
        }
        else
        {
            tags.Add(tag.Name);
        }

        model.CustomTags = CustomTagHelper.Serialize(tags);
    }

    public static void Toggle(DashboardFilter filter, ManagedTag tag)
    {
        if (TryGetSystemTag(tag, out var systemTag))
        {
            filter.Tags = (filter.Tags & systemTag) == systemTag
                ? filter.Tags & ~systemTag
                : filter.Tags | systemTag;
            return;
        }

        var existing = filter.CustomTags.FirstOrDefault(x => x.Equals(tag.Name, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            filter.CustomTags.Remove(existing);
        }
        else
        {
            filter.CustomTags.Add(tag.Name);
        }
    }

    public static string GetCanonicalName(string name)
    {
        var definition = SystemDefinitions.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        return definition?.Name ?? name.Trim();
    }

    public static string NormalizeAccentColor(string? accentColor)
    {
        return accentColor?.Trim().ToLowerInvariant() switch
        {
            "status-blue" or "blue" => "status-blue",
            "status-orange" or "orange" => "status-orange",
            "status-purple" or "purple" => "status-purple",
            "status-neutral" or "neutral" or "gray" or "grey" => "status-neutral",
            "status-red" or "red" => "status-red",
            "status-violet" or "violet" => "status-violet",
            "status-green" or "green" => "status-green",
            _ => string.Empty
        };
    }

    public static bool TryGetSystemTag(ManagedTag tag, out TicketTags systemTag)
    {
        if (tag.TicketTagValue.HasValue)
        {
            systemTag = (TicketTags)tag.TicketTagValue.Value;
            return true;
        }

        systemTag = TicketTags.None;
        return false;
    }

    private static ManagedSystemTagDefinition? FindDefinition(ManagedTag tag)
    {
        if (!tag.TicketTagValue.HasValue)
        {
            return null;
        }

        return SystemDefinitions.FirstOrDefault(x => x.Value == (TicketTags)tag.TicketTagValue.Value);
    }
}
