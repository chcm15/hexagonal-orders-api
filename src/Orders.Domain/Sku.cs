using System.Text.RegularExpressions;

namespace Orders.Domain;

/// <summary>Stock keeping unit. Stored in upper case so "cam-01" and "CAM-01" are the same product.</summary>
public sealed partial record Sku
{
    /// <summary>Letters, digits and hyphens, 3 to 32 characters. Also used by the API validation.</summary>
    public const string Pattern = "^[A-Za-z0-9][A-Za-z0-9-]{2,31}$";

    private Sku(string value) => Value = value;

    public string Value { get; }

    public static Sku From(string? value)
    {
        var candidate = value?.Trim() ?? string.Empty;
        if (!SkuRegex().IsMatch(candidate))
        {
            throw new DomainException("sku.invalid", "SKU deve ter de 3 a 32 caracteres, entre letras, números e hífen.");
        }

        return new Sku(candidate.ToUpperInvariant());
    }

    public override string ToString() => Value;

    [GeneratedRegex(Pattern)]
    private static partial Regex SkuRegex();
}
