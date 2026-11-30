namespace TechDemos.JdeHelpers;

/// <summary>
/// Formats and parses common JD Edwards document identity triples (KCOO / DCT / DOCO).
/// </summary>
public readonly record struct JdeDocumentKey(string Company, string DocumentType, long DocumentNumber)
{
    /// <summary>
    /// Builds a canonical key string: <c>KCOO|DCT|DOCO</c>.
    /// </summary>
    public string ToCanonical()
    {
        if (string.IsNullOrWhiteSpace(Company))
        {
            throw new InvalidOperationException("Company (KCOO) is required.");
        }

        if (string.IsNullOrWhiteSpace(DocumentType))
        {
            throw new InvalidOperationException("Document type (DCT) is required.");
        }

        if (DocumentNumber < 0)
        {
            throw new InvalidOperationException("Document number (DOCO) must be non-negative.");
        }

        return $"{Company.Trim().ToUpperInvariant()}|{DocumentType.Trim().ToUpperInvariant()}|{DocumentNumber}";
    }

    /// <summary>
    /// Parses a canonical <c>KCOO|DCT|DOCO</c> string.
    /// </summary>
    public static JdeDocumentKey Parse(string canonical)
    {
        if (string.IsNullOrWhiteSpace(canonical))
        {
            throw new ArgumentException("Canonical key is required.", nameof(canonical));
        }

        var parts = canonical.Split('|', StringSplitOptions.TrimEntries);
        if (parts.Length != 3)
        {
            throw new FormatException("Expected KCOO|DCT|DOCO.");
        }

        if (!long.TryParse(parts[2], out var doco))
        {
            throw new FormatException("DOCO must be an integer.");
        }

        return new JdeDocumentKey(parts[0].ToUpperInvariant(), parts[1].ToUpperInvariant(), doco);
    }
}
