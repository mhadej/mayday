using System.ComponentModel.DataAnnotations;

namespace Mayday.Models;

public class DocumentTemplate
{
    public int Id { get; set; }

    [Required]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    public string Slug { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Kicker { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    public bool UseEnglishLabels { get; set; }

    [MaxLength(260)]
    public string PortalNote { get; set; } = string.Empty;

    public string PolicyLines { get; set; } = string.Empty;

    [MaxLength(120)]
    public string PrivacyTitle { get; set; } = string.Empty;

    public string PrivacyNotice { get; set; } = string.Empty;

    [MaxLength(120)]
    public string StaffSignatureLabel { get; set; } = string.Empty;

    [MaxLength(120)]
    public string CustomerSignatureLabel { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
