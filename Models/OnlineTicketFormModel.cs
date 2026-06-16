using System.ComponentModel.DataAnnotations;

namespace Mayday.Models;

public class OnlineTicketFormModel
{
    [Required(ErrorMessage = "Podaj prefiks telefonu.")]
    [RegularExpression(@"^\d{1,3}$", ErrorMessage = "Podaj prefiks telefonu składający się z maksymalnie 3 cyfr.")]
    public string CustomerPhonePrefix { get; set; } = PhoneNumberHelper.DefaultPrefix;

    [Required(ErrorMessage = "Podaj numer telefonu.")]
    [RegularExpression(@"^\d{1,9}$", ErrorMessage = "Podaj numer telefonu składający się z maksymalnie 9 cyfr.")]
    public string CustomerPhone { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Podaj poprawny adres email.")]
    public string CustomerEmail { get; set; } = string.Empty;

    public string? LaptopPassword { get; set; }

    [Required(ErrorMessage = "Podaj markę sprzętu.")]
    public string Brand { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj model sprzętu.")]
    public string Model { get; set; } = string.Empty;

    public string? SerialNumber { get; set; }

    [Required(ErrorMessage = "Opisz usterkę.")]
    public string IssueDescription { get; set; } = string.Empty;

    public string? CustomerRemarks { get; set; }
}
