using Mayday.Data;
using Mayday.Models;
using Microsoft.EntityFrameworkCore;

namespace Mayday.Services;

public class KnowledgeBaseService(AppDbContext db)
{
    public async Task<List<KnowledgeBaseItem>> GetChildrenAsync(int? parentId)
    {
        return await db.KnowledgeBaseItems
            .AsNoTracking()
            .Where(x => x.ParentId == parentId)
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Title)
            .ToListAsync();
    }

    public async Task<KnowledgeBaseItem?> GetItemAsync(int id)
    {
        return await db.KnowledgeBaseItems
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<List<KnowledgeBaseItem>> GetBreadcrumbsAsync(int? parentId)
    {
        if (!parentId.HasValue)
        {
            return [];
        }

        var chain = new List<KnowledgeBaseItem>();
        var currentId = parentId;
        while (currentId.HasValue)
        {
            var item = await db.KnowledgeBaseItems
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == currentId.Value);

            if (item is null)
            {
                break;
            }

            chain.Add(item);
            currentId = item.ParentId;
        }

        chain.Reverse();
        return chain;
    }

    public async Task<KnowledgeBaseItem> CreateItemAsync(int? parentId, string title, KnowledgeBaseItemType itemType, string updatedBy)
    {
        var nextOrder = await db.KnowledgeBaseItems
            .Where(x => x.ParentId == parentId)
            .Select(x => (int?)x.DisplayOrder)
            .MaxAsync() ?? 0;

        var now = DateTime.Now;
        var item = new KnowledgeBaseItem
        {
            ParentId = parentId,
            Title = title.Trim(),
            ItemType = itemType,
            IconKey = ResolveIconKey(itemType, title),
            DisplayOrder = nextOrder + 1,
            UpdatedBy = updatedBy,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.KnowledgeBaseItems.Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    public async Task UpdateArticleAsync(int id, string title, string causes, string diagnosticSteps, string tips, string updatedBy)
    {
        var item = await db.KnowledgeBaseItems.FirstAsync(x => x.Id == id);
        item.Title = title.Trim();
        item.Causes = causes.Trim();
        item.DiagnosticSteps = diagnosticSteps.Trim();
        item.Tips = tips.Trim();
        item.UpdatedBy = updatedBy;
        item.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync();
    }

    public async Task DeleteItemAsync(int id)
    {
        var item = await db.KnowledgeBaseItems.FirstAsync(x => x.Id == id);
        if (item.ItemType == KnowledgeBaseItemType.Category)
        {
            var hasChildren = await db.KnowledgeBaseItems.AnyAsync(x => x.ParentId == id);
            if (hasChildren)
            {
                throw new InvalidOperationException("Nie można usunąć kategorii, która zawiera artykuły lub podkategorie.");
            }
        }

        db.KnowledgeBaseItems.Remove(item);
        await db.SaveChangesAsync();
    }

    private static string ResolveIconKey(KnowledgeBaseItemType itemType, string title)
    {
        if (itemType == KnowledgeBaseItemType.Article)
        {
            return "article";
        }

        var normalized = title.Trim().ToLowerInvariant();
        if (normalized.Contains("laptop"))
        {
            return "laptop";
        }

        if (normalized is "pc" or "komputer")
        {
            return "pc";
        }

        return "folder";
    }
}
