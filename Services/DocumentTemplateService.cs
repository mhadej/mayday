using System.Globalization;
using System.Text;
using Mayday.Data;
using Mayday.Models;
using Microsoft.EntityFrameworkCore;

namespace Mayday.Services;

public class DocumentTemplateService(AppDbContext db)
{
    public async Task<List<DocumentTemplate>> GetTemplatesAsync()
    {
        return await db.DocumentTemplates
            .AsNoTracking()
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Name)
            .ToListAsync();
    }

    public async Task<DocumentTemplate?> GetTemplateBySlugAsync(string slug)
    {
        var normalized = NormalizeSlug(slug);
        return await db.DocumentTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Slug == normalized);
    }

    public async Task<DocumentTemplate?> GetTemplateAsync(int id)
    {
        return await db.DocumentTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<int> CreateTemplateAsync(DocumentTemplateEditorModel model)
    {
        var normalizedSlug = NormalizeSlug(model.Slug);
        await EnsureUniqueSlugAsync(normalizedSlug, null);

        var nextOrder = await db.DocumentTemplates.Select(x => (int?)x.DisplayOrder).MaxAsync() ?? 0;
        var entity = new DocumentTemplate
        {
            Name = model.Name.Trim(),
            Slug = normalizedSlug,
            Kicker = model.Kicker.Trim(),
            Title = model.Title.Trim(),
            UseEnglishLabels = model.UseEnglishLabels,
            PortalNote = model.PortalNote.Trim(),
            PolicyLines = NormalizeMultiline(model.PolicyLines),
            PrivacyTitle = model.PrivacyTitle.Trim(),
            PrivacyNotice = model.PrivacyNotice.Trim(),
            StaffSignatureLabel = model.StaffSignatureLabel.Trim(),
            CustomerSignatureLabel = model.CustomerSignatureLabel.Trim(),
            DisplayOrder = nextOrder + 1,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        };

        db.DocumentTemplates.Add(entity);
        await db.SaveChangesAsync();
        return entity.Id;
    }

    public async Task UpdateTemplateAsync(DocumentTemplateEditorModel model)
    {
        var entity = await db.DocumentTemplates.FirstAsync(x => x.Id == model.Id);
        var normalizedSlug = NormalizeSlug(model.Slug);
        await EnsureUniqueSlugAsync(normalizedSlug, model.Id);

        entity.Name = model.Name.Trim();
        entity.Slug = normalizedSlug;
        entity.Kicker = model.Kicker.Trim();
        entity.Title = model.Title.Trim();
        entity.UseEnglishLabels = model.UseEnglishLabels;
        entity.PortalNote = model.PortalNote.Trim();
        entity.PolicyLines = NormalizeMultiline(model.PolicyLines);
        entity.PrivacyTitle = model.PrivacyTitle.Trim();
        entity.PrivacyNotice = model.PrivacyNotice.Trim();
        entity.StaffSignatureLabel = model.StaffSignatureLabel.Trim();
        entity.CustomerSignatureLabel = model.CustomerSignatureLabel.Trim();
        entity.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync();
    }

    public async Task DeleteTemplateAsync(int id)
    {
        var entity = await db.DocumentTemplates.FirstAsync(x => x.Id == id);
        db.DocumentTemplates.Remove(entity);
        await db.SaveChangesAsync();
    }

    public static DocumentTemplateEditorModel ToEditor(DocumentTemplate template)
    {
        return new DocumentTemplateEditorModel
        {
            Id = template.Id,
            Name = template.Name,
            Slug = template.Slug,
            Kicker = template.Kicker,
            Title = template.Title,
            UseEnglishLabels = template.UseEnglishLabels,
            PortalNote = template.PortalNote,
            PolicyLines = template.PolicyLines,
            PrivacyTitle = template.PrivacyTitle,
            PrivacyNotice = template.PrivacyNotice,
            StaffSignatureLabel = template.StaffSignatureLabel,
            CustomerSignatureLabel = template.CustomerSignatureLabel
        };
    }

    public static string NormalizeSlug(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return string.Empty;
        }

        var decomposed = normalized.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder();
        var previousDash = false;

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                previousDash = false;
                continue;
            }

            if (previousDash)
            {
                continue;
            }

            builder.Append('-');
            previousDash = true;
        }

        return builder.ToString().Trim('-');
    }

    private static string NormalizeMultiline(string value)
    {
        return string.Join(Environment.NewLine,
            value.Replace("\r\n", "\n")
                .Split('\n')
                .Select(line => line.TrimEnd()));
    }

    private async Task EnsureUniqueSlugAsync(string slug, int? currentId)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new InvalidOperationException("Slug dokumentu nie może być pusty.");
        }

        var exists = await db.DocumentTemplates
            .AnyAsync(x => x.Id != currentId && x.Slug == slug);
        if (exists)
        {
            throw new InvalidOperationException("Dokument o takim slug-u już istnieje.");
        }
    }
}
