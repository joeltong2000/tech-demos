using JdeE1LogTriage.Models;

namespace JdeE1LogTriage.Correlation;

public static class IncidentCorrelator
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(8);

    public static IReadOnlyList<Incident> Correlate(IReadOnlyList<LogEvent> events)
    {
        var timed = events.Where(e => e.Timestamp != DateTimeOffset.MinValue).ToList();
        var seeds = timed.Where(IsSeed).ToList();
        if (seeds.Count == 0)
        {
            return [];
        }

        var parent = Enumerable.Range(0, seeds.Count).ToArray();

        int Find(int i)
        {
            while (parent[i] != i)
            {
                parent[i] = parent[parent[i]];
                i = parent[i];
            }

            return i;
        }

        void Union(int a, int b)
        {
            a = Find(a);
            b = Find(b);
            if (a != b)
            {
                parent[b] = a;
            }
        }

        for (var i = 0; i < seeds.Count; i++)
        {
            for (var j = i + 1; j < seeds.Count; j++)
            {
                if (Related(seeds[i], seeds[j]))
                {
                    Union(i, j);
                }
            }
        }

        var clusters = seeds
            .Select((seed, index) => (seed, root: Find(index)))
            .GroupBy(x => x.root)
            .Select(g => g.Select(x => x.seed).ToList())
            .Where(cluster => cluster.Any(IsPrimaryFailure))
            .ToList();

        var incidents = new List<Incident>();
        var n = 1;
        foreach (var cluster in clusters.OrderBy(c => c.Min(e => e.Timestamp)))
        {
            var start = cluster.Min(e => e.Timestamp) - TimeSpan.FromSeconds(90);
            var end = cluster.Max(e => e.Timestamp) + TimeSpan.FromMinutes(2);
            var pids = cluster.Select(e => e.Pid).Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().ToHashSet(StringComparer.Ordinal);
            var users = cluster.Select(e => e.User).Where(u => !string.IsNullOrWhiteSpace(u)).Distinct().ToHashSet(StringComparer.Ordinal);
            var sessions = cluster.Select(e => e.SessionId).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToHashSet(StringComparer.Ordinal);
            var families = cluster.Select(Family).Where(f => f is not null).Cast<string>().Distinct().ToHashSet(StringComparer.Ordinal);
            var bsfns = cluster.Select(e => NormalizeBsfn(e.Bsfn)).Where(b => b is not null).Cast<string>().Distinct().ToHashSet(StringComparer.Ordinal);

            foreach (var extra in timed.Where(e => e.Timestamp >= start && e.Timestamp <= end))
            {
                if (!string.IsNullOrWhiteSpace(extra.Pid) && cluster.Any(c => c.Pid == extra.Pid))
                {
                    pids.Add(extra.Pid);
                }

                if (!string.IsNullOrWhiteSpace(extra.User) && cluster.Any(c => Family(c) is not null && Family(c) == Family(extra)))
                {
                    users.Add(extra.User);
                }
            }

            var attached = timed.Where(e =>
                    e.Timestamp >= start
                    && e.Timestamp <= end
                    && (cluster.Contains(e)
                        || SharesPid(e, pids)
                        || SharesUser(e, users)
                        || SharesSession(e, sessions)
                        || SharesBsfn(e, bsfns)
                        || (Family(e) is not null && families.Contains(Family(e)!))
                        || MentionsCluster(e, pids, users, bsfns, sessions)))
                .Distinct()
                .OrderBy(e => e.Timestamp)
                .ThenBy(e => e.RelativePath, StringComparer.OrdinalIgnoreCase)
                .ThenBy(e => e.LineNumber)
                .ToList();

            var pid = MostCommon(attached.Select(e => e.Pid));
            var user = MostCommon(attached.Select(e => e.User));
            var bsfn = MostCommon(attached.Select(e => e.Bsfn));
            var keys = BuildKeys(attached, pid, user, bsfn);
            var severity = attached.Max(e => e.Severity);

            incidents.Add(new Incident
            {
                Id = $"INC-{n:000}",
                Title = TitleFor(attached, pid, user, bsfn),
                Severity = severity,
                Start = attached.Min(e => e.Timestamp),
                End = attached.Max(e => e.Timestamp),
                User = user,
                Pid = pid,
                Bsfn = bsfn,
                CorrelationKeys = keys,
                Events = attached
            });
            n++;
        }

        return incidents;
    }

    private static bool IsSeed(LogEvent e)
    {
        if (IsPrimaryFailure(e))
        {
            return true;
        }

        return e.Severity is Severity.Error or Severity.Severe or Severity.Fatal
            && (Family(e) is not null || !string.IsNullOrWhiteSpace(e.ErrorCode));
    }

    private static bool IsPrimaryFailure(LogEvent e)
    {
        var text = $"{e.ErrorCode} {e.Message} {e.Raw}";
        return ContainsAny(
            text,
            "ORA-00060",
            "JDB9900401",
            "COB0000001",
            "COSE#1000",
            "COSE#1017",
            "BEA-000337",
            "JDBMaxPoolSizeException",
            "Zombie",
            "deadlock",
            "pool exhausted",
            "E1UserSession timeout",
            "Cannot find the user session");
    }

    private static bool Related(LogEvent a, LogEvent b)
    {
        var dt = (a.Timestamp - b.Timestamp).Duration();
        if (dt > Window)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(a.Pid) && a.Pid == b.Pid)
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(a.User) && a.User == b.User)
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(a.SessionId) && a.SessionId == b.SessionId)
        {
            return true;
        }

        var familyA = Family(a);
        var familyB = Family(b);
        if (familyA is not null && familyA == familyB)
        {
            return true;
        }

        if (dt <= TimeSpan.FromMinutes(2)
            && IsStuckThreadSignal(a)
            && IsStuckThreadSignal(b))
        {
            return true;
        }

        var bsfnA = NormalizeBsfn(a.Bsfn);
        var bsfnB = NormalizeBsfn(b.Bsfn);
        if (bsfnA is not null && bsfnA == bsfnB)
        {
            return true;
        }

        return Mentions(a, b) || Mentions(b, a);
    }

    private static string? Family(LogEvent e)
    {
        var text = $"{e.ErrorCode} {e.Message} {e.Raw} {e.Bsfn} {e.Table} {e.Pid} {e.ObjectName} {e.SessionId}";
        if (ContainsAny(text, "F4211FS", "B4200310", "ORA-00060", "P42101", "10482", "884421", "COSE#1000"))
        {
            return "sales-order-lock";
        }

        if (ContainsAny(text, "COB0000001", "COSE#1017", "Zombie", "10501", "F4311", "B4302180", "P4310", "884502"))
        {
            return "kernel-crash";
        }

        if (ContainsAny(text, "R42565", "JDBMaxPoolSizeException", "pool exhausted", "22018", "maxConnection", "884610", "maximum capacity"))
        {
            return "ube-pool";
        }

        if (e.Table == "F4211" && e.Pid == "10482")
        {
            return "sales-order-lock";
        }

        if (e.Table == "F4211" && e.Pid == "22018")
        {
            return "ube-pool";
        }

        return null;
    }

    private static bool IsStuckThreadSignal(LogEvent e)
    {
        var text = $"{e.ErrorCode} {e.Message} {e.Raw}";
        return ContainsAny(text, "BEA-000337", "STUCK thread", "STUCK threads", "[STUCK]");
    }

    private static bool Mentions(LogEvent source, LogEvent other)
    {
        var text = source.Raw + " " + source.Message;
        if (!string.IsNullOrWhiteSpace(other.Pid) && text.Contains(other.Pid, StringComparison.Ordinal))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(other.User) && text.Contains(other.User, StringComparison.Ordinal))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(other.SessionId) && text.Contains(other.SessionId, StringComparison.Ordinal))
        {
            return true;
        }

        return !string.IsNullOrWhiteSpace(other.Bsfn) && text.Contains(other.Bsfn, StringComparison.Ordinal);
    }

    private static bool SharesPid(LogEvent e, HashSet<string?> pids) =>
        !string.IsNullOrWhiteSpace(e.Pid) && pids.Contains(e.Pid);

    private static bool SharesUser(LogEvent e, HashSet<string?> users) =>
        !string.IsNullOrWhiteSpace(e.User) && users.Contains(e.User);

    private static bool SharesSession(LogEvent e, HashSet<string?> sessions) =>
        !string.IsNullOrWhiteSpace(e.SessionId) && sessions.Contains(e.SessionId);

    private static bool SharesBsfn(LogEvent e, HashSet<string> bsfns)
    {
        var normalized = NormalizeBsfn(e.Bsfn);
        return normalized is not null && bsfns.Contains(normalized);
    }

    private static bool MentionsCluster(
        LogEvent e,
        HashSet<string?> pids,
        HashSet<string?> users,
        HashSet<string> bsfns,
        HashSet<string?> sessions)
    {
        var text = e.Raw + " " + e.Message + " " + (e.StackTrace ?? "");
        return pids.Any(p => p is not null && text.Contains(p, StringComparison.Ordinal))
            || users.Any(u => u is not null && text.Contains(u, StringComparison.Ordinal))
            || sessions.Any(s => s is not null && text.Contains(s, StringComparison.Ordinal))
            || bsfns.Any(b => text.Contains(b, StringComparison.Ordinal));
    }

    private static string? NormalizeBsfn(string? bsfn)
    {
        if (string.IsNullOrWhiteSpace(bsfn))
        {
            return null;
        }

        if (bsfn.StartsWith("F4211FS", StringComparison.Ordinal) || bsfn == "B4200310")
        {
            return "B4200310";
        }

        if (bsfn.StartsWith("F4311", StringComparison.Ordinal) || bsfn == "B4302180")
        {
            return "B4302180";
        }

        if (bsfn.StartsWith("R42565", StringComparison.Ordinal))
        {
            return "R42565";
        }

        return bsfn;
    }

    private static string TitleFor(IReadOnlyList<LogEvent> events, string? pid, string? user, string? bsfn)
    {
        var text = string.Join(' ', events.Select(e => $"{e.ErrorCode} {e.Message} {e.Pid} {e.Bsfn}"));
        if (ContainsAny(text, "ORA-00060", "deadlock", "F4211FSEndDoc", "COSE#1000"))
        {
            return $"Sales order F4211 deadlock / CallObject timeout (PID {pid ?? "?"}, user {user ?? "?"})";
        }

        if (ContainsAny(text, "COB0000001", "COSE#1017", "Zombie"))
        {
            return $"CallObject kernel crash / zombie (PID {pid ?? "?"}, user {user ?? "?"})";
        }

        if (ContainsAny(text, "R42565", "JDBMaxPoolSizeException", "pool exhausted"))
        {
            return $"UBE R42565 database timeout and JDBj pool exhaustion (PID {pid ?? "?"}, user {user ?? "?"})";
        }

        return $"Correlated incident PID {pid ?? "?"} user {user ?? "?"} BSFN {bsfn ?? "?"}";
    }

    private static IReadOnlyList<string> BuildKeys(IReadOnlyList<LogEvent> events, string? pid, string? user, string? bsfn)
    {
        var keys = new List<string>();
        if (!string.IsNullOrWhiteSpace(pid))
        {
            keys.Add($"pid:{pid}");
        }

        if (!string.IsNullOrWhiteSpace(user))
        {
            keys.Add($"user:{user}");
        }

        if (!string.IsNullOrWhiteSpace(bsfn))
        {
            keys.Add($"bsfn:{bsfn}");
        }

        foreach (var code in events.Select(e => e.ErrorCode).Where(c => !string.IsNullOrWhiteSpace(c)).Distinct())
        {
            keys.Add($"code:{code}");
        }

        return keys;
    }

    private static string? MostCommon(IEnumerable<string?> values) =>
        values.Where(v => !string.IsNullOrWhiteSpace(v))
            .GroupBy(v => v!)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .FirstOrDefault();

    private static bool ContainsAny(string text, params string[] needles) =>
        needles.Any(n => text.Contains(n, StringComparison.OrdinalIgnoreCase));
}
