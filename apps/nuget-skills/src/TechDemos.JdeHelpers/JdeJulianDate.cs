namespace TechDemos.JdeHelpers;

/// <summary>
/// Converts between calendar dates and JD Edwards Julian dates (CYYDDD).
/// Century code: 0 = 1900s, 1 = 2000s.
/// </summary>
public static class JdeJulianDate
{
    /// <summary>
    /// Converts a calendar date to a JDE Julian integer (CYYDDD).
    /// </summary>
    public static int ToJulian(DateOnly date)
    {
        if (date.Year is < 1900 or > 2099)
        {
            throw new ArgumentOutOfRangeException(nameof(date), date, "Supported years are 1900–2099.");
        }

        var century = date.Year >= 2000 ? 1 : 0;
        var yearInCentury = date.Year % 100;
        return (century * 100_000) + (yearInCentury * 1_000) + date.DayOfYear;
    }

    /// <summary>
    /// Parses a JDE Julian integer (CYYDDD) into a calendar date.
    /// </summary>
    public static DateOnly FromJulian(int julian)
    {
        if (julian is < 0 or > 199_366)
        {
            throw new ArgumentOutOfRangeException(nameof(julian), julian, "Expected a CYYDDD value.");
        }

        var century = julian / 100_000;
        var remainder = julian % 100_000;
        var yearInCentury = remainder / 1_000;
        var dayOfYear = remainder % 1_000;

        if (century is not (0 or 1))
        {
            throw new ArgumentOutOfRangeException(nameof(julian), julian, "Century code must be 0 or 1.");
        }

        if (dayOfYear is < 1 or > 366)
        {
            throw new ArgumentOutOfRangeException(nameof(julian), julian, "Day-of-year must be 1–366.");
        }

        var year = (century == 1 ? 2000 : 1900) + yearInCentury;
        try
        {
            return DateOnly.FromDayNumber(new DateOnly(year, 1, 1).DayNumber + dayOfYear - 1);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            throw new ArgumentOutOfRangeException(nameof(julian), julian, $"Invalid day-of-year for {year}: {ex.Message}");
        }
    }

    /// <summary>
    /// Formats a JDE Julian integer as a zero-padded CYYDDD string.
    /// </summary>
    public static string Format(int julian) => julian.ToString("D6");
}
