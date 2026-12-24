using System.Globalization;

namespace JdeE1LogTriage.Parsing;

internal static class TimestampParser
{
    public static readonly TimeSpan EasternOffset = TimeSpan.FromHours(-5);
    public const int DemoYear = 2026;

    public static DateTimeOffset ParseJdeKernel(string stamp)
    {
        var parsed = DateTime.ParseExact(
            stamp,
            "ddd MMM d HH:mm:ss.ffffff",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None);
        return WithDemoYear(parsed);
    }

    public static DateTimeOffset ParseJdeDebug(string stamp)
    {
        var parsed = DateTime.ParseExact(
            stamp,
            "MMM d HH:mm:ss.ffffff",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None);
        return WithDemoYear(parsed);
    }

    public static DateTimeOffset ParseJas(string stamp)
    {
        var parsed = DateTime.ParseExact(
            stamp,
            "d MMM yyyy HH:mm:ss,fff",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None);
        return new DateTimeOffset(parsed, EasternOffset);
    }

    public static DateTimeOffset ParseWebLogic(string stamp)
    {
        var parsed = DateTime.ParseExact(
            stamp,
            "MMM d, yyyy, h:mm:ss,fff tt 'EST'",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None);
        return new DateTimeOffset(parsed, EasternOffset);
    }

    private static DateTimeOffset WithDemoYear(DateTime parsed)
    {
        var dated = new DateTime(DemoYear, parsed.Month, parsed.Day, parsed.Hour, parsed.Minute, parsed.Second, parsed.Millisecond, DateTimeKind.Unspecified)
            .AddTicks(parsed.Ticks % TimeSpan.TicksPerMillisecond);
        return new DateTimeOffset(dated, EasternOffset);
    }
}
