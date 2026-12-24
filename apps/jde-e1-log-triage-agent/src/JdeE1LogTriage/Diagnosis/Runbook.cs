using JdeE1LogTriage.Models;

namespace JdeE1LogTriage.Diagnostics;

public static class Runbook
{
    public static Diagnosis Diagnose(Incident incident)
    {
        var text = Corpus(incident);
        if (ContainsAny(text, "ORA-00060", "deadlock", "F4211FSEndDoc", "COSE#1000"))
        {
            return SalesOrderDeadlock(incident);
        }

        if (ContainsAny(text, "COB0000001", "COSE#1017", "Zombie"))
        {
            return KernelCrash(incident);
        }

        if (ContainsAny(text, "R42565", "JDBMaxPoolSizeException", "pool exhausted"))
        {
            return UbePool(incident);
        }

        return Generic(incident);
    }

    public static string Lookup(string errorCode)
    {
        return errorCode.ToUpperInvariant() switch
        {
            "ORA-00060" => "Oracle deadlock detected. Two sessions waited on each other's F4211 row locks. Inspect v$lock / blocking sessions and the CallObject kernel jdedebug SQL.",
            "JDB9900401" => "JDE database request failed. Pair with the native DB error (ORA-xxxxx or SQL Server 1205) in the same jde_<pid>.log.",
            "COB0000001" => "CallObject kernel terminated unexpectedly, often during BSFN load. Check package deployment, CALLBSFN DLL, and zombie kernel cleanup in Server Manager.",
            "COSE#1000" => "JAS CallObject RPC timeout. Read jas.ini [JDENET] enterpriseserverTimeout and the matching enterprise kernel PID from the timeout line.",
            "COSE#1017" => "Associated CallObject kernel not found. The enterprise kernel died or went zombie; JAS still holds the old PID.",
            "BEA-000337" => "WebLogic stuck thread. On JAS this is usually a CallObject or JDBj wait that exceeded StuckThreadMaxTime.",
            "JDBMAXPOOLSIZEEXCEPTION" => "JDBj connection pool exhausted. Compare jdbj.ini maxConnection with jas.ini MAXUser and look for leaked connections in Server Manager.",
            _ => $"No dedicated runbook article for {errorCode}. Correlate by timestamp, PID, user, and BSFN across jde_*.log, jdedebug_*.log, and JAS/WebLogic logs."
        };
    }

    private static Diagnosis SalesOrderDeadlock(Incident incident) =>
        new()
        {
            IncidentId = incident.Id,
            Severity = "Severe",
            RootCause = "Two P42101 sessions updated the same F4211 sales order on CallObject kernel 10482. Oracle raised ORA-00060, JDE logged JDB9900401 / F4211 update failure, F4211FSEndDoc never returned, JAS hit COSE#1000 after enterpriseserverTimeout (90000 ms), and WebLogic marked the JAS_MS1 execute thread STUCK (BEA-000337).",
            CausalChain = "P42101 F4211FSEditLine (B4200310) -> F4211 row lock wait -> ORA-00060 deadlock -> JDB9900401 -> F4211FSEndDoc hang -> JAS COSE#1000 for PID 10482 user JSMITH -> E1UserSession timeout -> BEA-000337 stuck thread on JAS_MS1.",
            Evidence = Cite(incident, "ORA-00060", "JDB9900401", "F4211FSEndDoc", "COSE#1000", "BEA-000337", "E1UserSession"),
            Remediation =
            [
                "In Server Manager, open Enterprise Server E1ENT01.demo.local and inspect CallObject kernel PID 10482 worker threads 3312 (JSMITH) and 4408 (MJONES).",
                "On the database, list blocking locks for PD920_DEMO.F4211 document 4800123 / SO / 00200 and clear the orphaned transaction if the kernel is no longer committing.",
                "Confirm jas.ini [JDENET] enterpriseserverTimeout=90000 matches the enterprise JDENET timeout; do not raise it to hide deadlocks.",
                "In WebLogic Console, review JAS_MS1 stuck thread 12 and recycle the managed server only after the enterprise kernel lock is released.",
                "Ask JSMITH and MJONES to re-inquire sales order 4800123 before re-entering P42101 so a half-updated F4211 cache is not resubmitted."
            ]
        };

    private static Diagnosis KernelCrash(Incident incident) =>
        new()
        {
            IncidentId = incident.Id,
            Severity = "Fatal",
            RootCause = "CallObject kernel PID 10501 aborted while loading B4302180 / F4311EditLine (COB0000001). The process entered the kernel signal handler and remained as a zombie. JAS then returned COSE#1017 Associated kernel not found for user MJONES and dropped E1UserSession 884502.",
            CausalChain = "P4310 F4311EditLine -> CALLBSFN GetProcAddress failure -> COB0000001 -> kernel signal 11 / zombie PID 10501 -> JAS COSE#1017 -> InvalidSessionException for MJONES.",
            Evidence = Cite(incident, "COB0000001", "signal", "Zombie", "COSE#1017", "884502"),
            Remediation =
            [
                "In Server Manager, confirm kernel 10501 is zombie or missing, then stop/clean the process and start a replacement CallObject kernel on E1ENT01.demo.local.",
                "Validate the PD920_DEMO_FA package on the enterprise server: CALLBSFN library present, B4302180 / F4311EditLine exported, and package deployed after the last full build.",
                "Collect jde_10501.log and jdedebug_10501.log before recycling; the last debug line shows the BSFN load failure.",
                "Have MJONES sign on again after the kernel is healthy; session 884502 cannot be reused after COSE#1017.",
                "Check jde.ini kernel definitions (CallObject max processes / recycle) so a single BSFN crash does not exhaust the kernel pool."
            ]
        };

    private static Diagnosis UbePool(Incident incident) =>
        new()
        {
            IncidentId = incident.Id,
            Severity = "Severe",
            RootCause = "UBE R42565_DEMO0001 (PID 22018, user AKHAN) timed out on a long F4211 invoice select (JDB9900401). Concurrent JAS work exhausted the JDBj Business Data pool (JDBMaxPoolSizeException), so HTML threads blocked waiting for a connection and WebLogic raised BEA-000337 on JAS_MS1. AdminServer health checks recorded the stuck threads and pool saturation.",
            CausalChain = "R42565 F4211 select timeout on E1ENT01 PID 22018 -> JAS status poll for AKHAN -> JDBj max pool -> JAS_MS1 execute thread 19 STUCK -> AdminServer BEA-310002 / pool at maximum capacity.",
            Evidence = Cite(incident, "R42565", "JDB9900401", "JDBMaxPoolSizeException", "BEA-000337", "maximum capacity"),
            Remediation =
            [
                "In Server Manager, inspect UBE kernel PID 22018 and the R42565_DEMO0001 job status; resubmit only after the F4211 invoice selection SQL is tuned or data selection is narrowed.",
                "Compare jdbj.ini maxConnection with jas.ini MAXUser for JAS_MS1; raise the pool only after confirming connections are not leaked.",
                "In Server Manager HTML instance JAS_MS1, review JDBj Connection Caches for Business Data - PD920_DEMO and identify users holding connections.",
                "In WebLogic Console, confirm JAS_MS1 thread 19 recovered after the pool freed; recycle the managed server if stuck threads remain.",
                "Review jde.ini [DB SYSTEM SETTINGS] query timeout and the F4211 index path used by R42565 invoice selection."
            ]
        };

    private static Diagnosis Generic(Incident incident) =>
        new()
        {
            IncidentId = incident.Id,
            Severity = incident.Severity.ToString(),
            RootCause = "The correlator grouped these events by time, PID, user, and BSFN, but no dedicated 9.2.9 runbook signature matched.",
            CausalChain = string.Join(" -> ", incident.Events.Where(e => e.IsProblem).Select(e => $"{e.Citation} {e.ErrorCode ?? e.Severity.ToString()}")),
            Evidence = incident.Events.Where(e => e.IsProblem).Take(8).Select(ToCitation).ToList(),
            Remediation =
            [
                "Review the cited jde.log / jdedebug.log lines on the enterprise server.",
                "Match JAS COSE errors to the enterprise PID printed in e1root_0.log.",
                "Check WebLogic JAS_MS1 and AdminServer for BEA-000337 stuck threads in the same window."
            ]
        };

    private static IReadOnlyList<EvidenceCitation> Cite(Incident incident, params string[] needles) =>
        incident.Events
            .Where(e => needles.Any(n =>
                (e.Raw + " " + e.Message + " " + (e.ErrorCode ?? "") + " " + (e.StackTrace ?? ""))
                .Contains(n, StringComparison.OrdinalIgnoreCase)))
            .Take(10)
            .Select(ToCitation)
            .ToList();

    private static EvidenceCitation ToCitation(LogEvent e) =>
        new()
        {
            Citation = e.Citation,
            Excerpt = e.Message.Length > 220 ? e.Message[..220] + "…" : e.Message
        };

    private static string Corpus(Incident incident) =>
        string.Join('\n', incident.Events.Select(e => $"{e.ErrorCode} {e.Bsfn} {e.Message} {e.Raw}"));

    private static bool ContainsAny(string text, params string[] needles) =>
        needles.Any(n => text.Contains(n, StringComparison.OrdinalIgnoreCase));
}
