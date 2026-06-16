using System.ComponentModel.DataAnnotations;

namespace Mayday.Models;

public class KnowledgeBaseItem
{
    public int Id { get; set; }

    [Required]
    [MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    public KnowledgeBaseItemType ItemType { get; set; } = KnowledgeBaseItemType.Article;

    public int? ParentId { get; set; }
    public KnowledgeBaseItem? Parent { get; set; }

    public ICollection<KnowledgeBaseItem> Children { get; set; } = new List<KnowledgeBaseItem>();

    [MaxLength(40)]
    public string IconKey { get; set; } = string.Empty;

    public string Causes { get; set; } = string.Empty;
    public string DiagnosticSteps { get; set; } = string.Empty;
    public string Tips { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }

    [MaxLength(120)]
    public string UpdatedBy { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
