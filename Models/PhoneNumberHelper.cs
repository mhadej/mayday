using System.Text.RegularExpressions;

namespace Mayday.Models;

public sealed record PhoneNumberParts(string Prefix, string Number);

public static partial class PhoneNumberHelper
{
    public const string DefaultPrefix = "48";

    public static string Compose(string? prefix, string? number)
    {
        var normalizedPrefix = NormalizeDigits(prefix);
        var normalizedNumber = NormalizeDigits(number);

        if (!PrefixRegex().IsMatch(normalizedPrefix))
        {
            throw new InvalidOperationException("Podaj prefiks telefonu składający się z maksymalnie 3 cyfr.");
        }

        if (!NumberRegex().IsMatch(normalizedNumber))
        {
            throw new InvalidOperationException("Podaj numer telefonu składający się z maksymalnie 9 cyfr.");
        }

        return $"+{normalizedPrefix} {normalizedNumber}";
    }

    public static PhoneNumberParts Split(string? storedPhoneNumber)
    {
        if (string.IsNullOrWhiteSpace(storedPhoneNumber))
        {
            return new PhoneNumberParts(DefaultPrefix, string.Empty);
        }

        var normalized = storedPhoneNumber.Trim();
        if (normalized.StartsWith('+'))
        {
            var parts = normalized[1..]
                .Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 2)
            {
                return new PhoneNumberParts(NormalizeDigits(parts[0]), NormalizeDigits(parts[1]));
            }
        }

        var digits = NormalizeDigits(normalized);
        if (digits.Length <= 9)
        {
            return new PhoneNumberParts(DefaultPrefix, digits);
        }

        return new PhoneNumberParts(digits[..^9], digits[^9..]);
    }

    private static string NormalizeDigits(string? value) =>
        string.Concat((value ?? string.Empty).Where(char.IsDigit));

    [GeneratedRegex(@"^\d{1,3}$")]
    private static partial Regex PrefixRegex();

    [GeneratedRegex(@"^\d{1,9}$")]
    private static partial Regex NumberRegex();
}
