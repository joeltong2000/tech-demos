using JdeE1LogTriage.Models;
using JdeE1LogTriage.Parsing;

namespace JdeE1LogTriage.Tests;

public class ParserTests
{
    [Fact]
    public void Discovers_all_sample_log_families()
    {
        var logs = LogDiscovery.Discover(SamplePaths.LogsDirectory);
        Assert.Contains(logs, l => l.FileName == "jde_10482.log" && l.Kind == LogKind.JdeKernel);
        Assert.Contains(logs, l => l.FileName == "jdedebug_10482.log" && l.Kind == LogKind.JdeDebug);
        Assert.Contains(logs, l => l.FileName == "e1root_0.log" && l.Kind == LogKind.JasRoot);
        Assert.Contains(logs, l => l.FileName == "JAS_MS1.log" && l.Kind == LogKind.WebLogicManaged);
        Assert.Contains(logs, l => l.FileName == "AdminServer.log" && l.Kind == LogKind.WebLogicAdmin);
        Assert.Equal(9, logs.Count);
    }

    [Fact]
    public void Parses_enterprise_kernel_deadlock_and_pid()
    {
        var events = ParseNamed("jde_10482.log");
        var deadlock = Assert.Single(events, e => e.ErrorCode == "ORA-00060" && e.User == "JSMITH");
        Assert.Equal("10482", deadlock.Pid);
        Assert.Equal("3312", deadlock.Tid);
        Assert.Equal(LogKind.JdeKernel, deadlock.Kind);
        Assert.Contains(events, e => e.ErrorCode == "JDB9900401");
        Assert.Contains(events, e => e.Table == "F4211");
    }

    [Fact]
    public void Parses_jdedebug_sql_and_bsfn()
    {
        var events = ParseNamed("jdedebug_10482.log");
        Assert.Contains(events, e => e.Message.Contains("ENTER: F4211FSEditLine", StringComparison.Ordinal));
        Assert.Contains(events, e => e.Message.Contains("UPDATE PD920_DEMO.F4211", StringComparison.Ordinal) && e.Pid == "10482");
        Assert.Contains(events, e => e.ErrorCode == "ORA-00060");
    }

    [Fact]
    public void Parses_kernel_crash_and_ube_logs()
    {
        var crash = ParseNamed("jde_10501.log");
        Assert.Contains(crash, e => e.ErrorCode == "COB0000001" && e.Pid == "10501" && e.User == "MJONES");
        Assert.Contains(crash, e => e.Message.Contains("Zombie", StringComparison.OrdinalIgnoreCase));

        var ube = ParseNamed("jde_22018.log");
        Assert.Contains(ube, e => e.Pid == "22018" && e.ErrorCode == "JDB9900401");
        Assert.Contains(ube, e => e.Bsfn == "R42565" || (e.Message.Contains("R42565", StringComparison.Ordinal)));
    }

    [Fact]
    public void Parses_jas_timeout_session_and_pool_errors()
    {
        var events = ParseNamed("e1root_0.log");
        var timeout = Assert.Single(events, e => e.ErrorCode == "COSE#1000");
        Assert.Equal("10482", timeout.Pid);
        Assert.Equal("JSMITH", timeout.User);
        Assert.Equal("F4211FSEndDoc", timeout.Bsfn);
        Assert.Contains(events, e => e.ErrorCode == "COSE#1017" && e.User == "MJONES");
        Assert.Contains(events, e => e.ErrorCode == "JDBMaxPoolSizeException");
        Assert.Contains(events, e => e.StackTrace is not null && e.StackTrace.Contains("JDBMaxPoolSizeException", StringComparison.Ordinal));
    }

    [Fact]
    public void Parses_weblogic_stuck_thread_and_admin_health()
    {
        var jas = ParseNamed("JAS_MS1.log");
        var stuck = jas.Where(e => e.ErrorCode == "BEA-000337").ToList();
        Assert.True(stuck.Count >= 2);
        Assert.Contains(stuck, e => e.StackTrace is not null && e.StackTrace.Contains("CallObject", StringComparison.Ordinal) && e.Raw.Contains("JSMITH", StringComparison.Ordinal));
        Assert.Contains(stuck, e => e.User == "JSMITH" || e.Raw.Contains("JSMITH", StringComparison.Ordinal));
        Assert.All(jas, e => Assert.Equal("JAS_MS1", e.Server));

        var admin = ParseNamed("AdminServer.log");
        Assert.Contains(admin, e => e.Message.Contains("JAS_MS1", StringComparison.Ordinal) && e.Kind == LogKind.WebLogicAdmin);
        Assert.Contains(admin, e => e.Message.Contains("maximum capacity", StringComparison.OrdinalIgnoreCase));
    }

    private static IReadOnlyList<LogEvent> ParseNamed(string fileName)
    {
        var log = LogDiscovery.Discover(SamplePaths.LogsDirectory).Single(l => l.FileName == fileName);
        return LogParser.ParseFile(log);
    }
}
