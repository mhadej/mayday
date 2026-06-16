using Mayday.Data;
using Mayday.Models;
using Microsoft.EntityFrameworkCore;

namespace Mayday.Services;

public class ManagedTagService(AppDbContext db)
{
    public async Task<List<ManagedTag>> GetTagsAsync()
    {
        return await db.ManagedTags
            .AsNoTracking()
            .Where(x => !x.IsDeleted)
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Name)
            .ToListAsync();
    }

    public async Task AddTagAsync(string name)
    {
        var normalized = name.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return;
        }

        var canonicalName = ManagedTagCatalog.GetCanonicalName(normalized);
        var systemTag = ManagedTagCatalog.ResolveSystemTagByName(canonicalName);
        var existing = await db.ManagedTags.FirstOrDefaultAsync(x => x.Name.ToLower() == canonicalName.ToLower());
        if (existing is not null)
        {
            if (!existing.IsDeleted)
            {
                return;
            }

            existing.IsDeleted = false;
            existing.Name = canonicalName;
            existing.TicketTagValue = systemTag.HasValue ? (int)systemTag.Value : null;
            await db.SaveChangesAsync();
            return;
        }

        var nextOrder = await db.ManagedTags.Select(x => (int?)x.DisplayOrder).MaxAsync() ?? 0;
        db.ManagedTags.Add(new ManagedTag
        {
            Name = canonicalName,
            TicketTagValue = systemTag.HasValue ? (int)systemTag.Value : null,
            AccentColor = string.Empty,
            DisplayOrder = nextOrder + 1,
            CreatedAt = DateTime.Now
        });

        await db.SaveChangesAsync();
    }

    public async Task UpdateTagAsync(int id, string name, string accentColor)
    {
        var tag = await db.ManagedTags.FirstAsync(x => x.Id == id);
        var previousName = tag.Name;
        var normalized = name.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return;
        }

        var duplicate = await db.ManagedTags
            .AnyAsync(x => x.Id != id && !x.IsDeleted && x.Name.ToLower() == normalized.ToLower());
        if (duplicate)
        {
            return;
        }

        tag.Name = normalized;
        tag.AccentColor = ManagedTagCatalog.NormalizeAccentColor(accentColor);

        if (!tag.TicketTagValue.HasValue && !previousName.Equals(normalized, StringComparison.OrdinalIgnoreCase))
        {
            var tickets = await db.ServiceTickets.ToListAsync();
            foreach (var ticket in tickets)
            {
                var currentTags = CustomTagHelper.Parse(ticket.CustomTags);
                var changed = false;

                for (var index = 0; index < currentTags.Count; index++)
                {
                    if (!currentTags[index].Equals(previousName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    currentTags[index] = normalized;
                    changed = true;
                }

                if (changed)
                {
                    ticket.CustomTags = CustomTagHelper.Serialize(currentTags);
                }
            }
        }

        await db.SaveChangesAsync();
    }

    public async Task DeleteTagAsync(int id)
    {
        var tag = await db.ManagedTags.FirstAsync(x => x.Id == id);
        if (tag.IsDeleted)
        {
            return;
        }

        var tagName = tag.Name;
        var systemTag = tag.TicketTagValue.HasValue ? (TicketTags?)tag.TicketTagValue.Value : null;

        var tickets = await db.ServiceTickets.ToListAsync();
        foreach (var ticket in tickets)
        {
            if (systemTag.HasValue)
            {
                ticket.Tags &= ~systemTag.Value;
            }

            var currentTags = CustomTagHelper.Parse(ticket.CustomTags);
            if (currentTags.RemoveAll(x => x.Equals(tagName, StringComparison.OrdinalIgnoreCase)) > 0)
            {
                ticket.CustomTags = CustomTagHelper.Serialize(currentTags);
            }
        }

        tag.IsDeleted = true;
        await db.SaveChangesAsync();
    }
}
