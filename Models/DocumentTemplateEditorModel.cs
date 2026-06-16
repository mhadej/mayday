using System.ComponentModel.DataAnnotations;

namespace Mayday.Models;

public class DocumentTemplateEditorModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Podaj nazwę dokumentu.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj slug dokumentu.")]
    public string Slug { get; set; } = string.Empty;

    public string Kicker { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj tytuł dokumentu.")]
    public string Title { get; set; } = string.Empty;

    public bool UseEnglishLabels { get; set; }
    public string PortalNote { get; set; } = string.Empty;
    public string PolicyLines { get; set; } = string.Empty;
    public string PrivacyTitle { get; set; } = string.Empty;
    public string PrivacyNotice { get; set; } = string.Empty;
    public string StaffSignatureLabel { get; set; } = string.Empty;
    public string CustomerSignatureLabel { get; set; } = string.Empty;
}
