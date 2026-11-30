namespace TechDemos.JdeHelpers;

/// <summary>
/// Formats JD Edwards batch numbers (ICU-style) introduced in package 1.1.0.
/// </summary>
public static class JdeBatchNumber
{
    /// <summary>
    /// Formats a numeric batch as an 8-digit zero-padded string.
    /// </summary>
    public static string Format(long batchNumber)
    {
        if (batchNumber is < 0 or > 99_999_999)
        {
            throw new ArgumentOutOfRangeException(nameof(batchNumber), batchNumber, "Batch number must fit in 8 digits.");
        }

        return batchNumber.ToString("D8");
    }

    /// <summary>
    /// Tries to parse an 8-digit (or shorter numeric) batch string.
    /// </summary>
    public static bool TryParse(string value, out long batchNumber)
    {
        batchNumber = 0;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        if (!long.TryParse(value.Trim(), out var parsed))
        {
            return false;
        }

        if (parsed is < 0 or > 99_999_999)
        {
            return false;
        }

        batchNumber = parsed;
        return true;
    }
}
