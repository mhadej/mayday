using System.ComponentModel.DataAnnotations;

namespace Mayday.Models;

public class EmployeeAdminRow
{
    public int Id { get; set; }
    public string Login { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    public int OpenOwnedTicketsCount { get; set; }
    public int OwnedTicketsCount { get; set; }
}

public class CustomerAdminRow
{
    public int Id { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public int OpenTicketsCount { get; set; }
    public int TicketsCount { get; set; }
}

public class CreateEmployeeAdminModel
{
    [Required(ErrorMessage = "Podaj login użytkownika.")]
    [MaxLength(50, ErrorMessage = "Login może mieć maksymalnie 50 znaków.")]
    public string Login { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj nazwę użytkownika.")]
    [MaxLength(120, ErrorMessage = "Nazwa użytkownika może mieć maksymalnie 120 znaków.")]
    public string DisplayName { get; set; } = string.Empty;

    public bool IsAdmin { get; set; }

    [MaxLength(120, ErrorMessage = "Hasło może mieć maksymalnie 120 znaków.")]
    public string? Password { get; set; }
}

public class CreateCustomerAdminModel
{
    [Required(ErrorMessage = "Podaj prefiks telefonu klienta.")]
    [RegularExpression(@"^\d{1,3}$", ErrorMessage = "Podaj prefiks telefonu składający się z maksymalnie 3 cyfr.")]
    public string PhonePrefix { get; set; } = PhoneNumberHelper.DefaultPrefix;

    [Required(ErrorMessage = "Podaj numer telefonu klienta.")]
    [RegularExpression(@"^\d{1,9}$", ErrorMessage = "Podaj numer telefonu składający się z maksymalnie 9 cyfr.")]
    public string PhoneNumber { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Podaj poprawny adres email.")]
    public string? Email { get; set; }

    [MaxLength(16, ErrorMessage = "Hasło klienta może mieć maksymalnie 16 znaków.")]
    public string? Password { get; set; }
}
