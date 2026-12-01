import {
  failureRateByUbe,
  hourlySubmitHeat,
  longRunnersVsBaseline,
  overallFailureRate,
  queueBacklog,
  runtimeTrends,
  serverLoad,
  topErrorJobs,
  zeroRecordJobs,
} from "../kpis/compute";
import type {
  BatchJobRow,
  DashboardChart,
  DashboardKpi,
  DashboardSpec,
  DesignerOptions,
} from "../types";

const WIRING_NOTE =
  "Real E1 setup: publish an Orchestrator (Connector + Groovy/SQL over F986110/F986114), " +
  "host this HTML as a Classic Page UDO, and call the orchestration via e1pagehelper.js " +
  "(session auth, no credentials in the page). AI designs the HTML offline; runtime stays inside JDE.";

function pct(n: number): string {
  return `${(n * 100).toFixed(1)}%`;
}

function fmtSeconds(sec: number): string {
  if (sec < 60) return `${sec}s`;
  if (sec < 3600) return `${Math.round(sec / 60)}m`;
  return `${(sec / 3600).toFixed(1)}h`;
}

/** Scripted "AI" planner — deterministic KPI/chart selection from the history. */
export function designDashboardMock(
  rows: BatchJobRow[],
  options: DesignerOptions = {},
): DashboardSpec {
  const windowDays = options.windowDays ?? 60;
  const failRate = overallFailureRate(rows);
  const failures = failureRateByUbe(rows);
  const longRunners = longRunnersVsBaseline(rows, 2, 12);
  const queues = queueBacklog(rows);
  const errors = topErrorJobs(rows, 8);
  const trends = runtimeTrends(rows);
  const servers = serverLoad(rows);
  const zeros = zeroRecordJobs(rows);
  const heat = hourlySubmitHeat(rows);
  const waiting = rows.filter((r) => r.szStatus === "W").length;
  const topServer = servers[0];

  const kpis: DashboardKpi[] = [
    {
      id: "jobs_total",
      label: "Jobs in window",
      value: String(rows.length),
      tone: "info",
      detail: `${windowDays}-day history`,
    },
    {
      id: "failure_rate",
      label: "Failure rate",
      value: (failRate * 100).toFixed(1),
      unit: "%",
      tone: failRate > 0.07 ? "bad" : failRate > 0.04 ? "warn" : "ok",
      detail: "Finished jobs with status E",
    },
    {
      id: "queue_backlog",
      label: "Waiting now",
      value: String(waiting),
      tone: waiting > 20 ? "warn" : "ok",
      detail: "Status W across all queues",
    },
    {
      id: "server_skew",
      label: "Heaviest server",
      value: topServer ? pct(topServer.share) : "—",
      tone: topServer && topServer.share >= 0.45 ? "warn" : "ok",
      detail: topServer ? topServer.server : undefined,
    },
    {
      id: "long_runners",
      label: "Long-runners",
      value: String(longRunners.length),
      tone: longRunners.length > 8 ? "warn" : "info",
      detail: "≥2× UBE median runtime",
    },
    {
      id: "zero_record",
      label: "Zero-record UBEs",
      value: String(zeros.filter((z) => z.share >= 0.1).length),
      tone: "info",
      detail: "UBEs with ≥10% zero-record runs",
    },
  ];

  const charts: DashboardChart[] = [
    {
      id: "failure_by_ube",
      type: "hbar",
      title: "Failure rate by UBE",
      subtitle: "Finished jobs only",
      valueLabel: "%",
      points: failures.slice(0, 10).map((f) => ({
        label: f.ube,
        value: Math.round(f.failureRate * 1000) / 10,
        meta: `${f.errors}/${f.total} errors`,
      })),
    },
    {
      id: "long_runners",
      type: "table",
      title: "Long-runners vs baseline",
      subtitle: "Runtime ≥ 2× UBE median",
      points: longRunners.map((l) => ({
        label: `${l.ube}/${l.version} #${l.jobNumber}`,
        value: l.runtimeSeconds,
        secondary: Math.round(l.ratio * 10) / 10,
        meta: `${fmtSeconds(l.runtimeSeconds)} · ${l.ratio.toFixed(1)}× · ${l.server}`,
      })),
    },
    {
      id: "queue_backlog",
      type: "bar",
      title: "Queue backlog & volume",
      subtitle: "Waiting vs total submitted",
      points: queues.map((q) => ({
        label: q.queue,
        value: q.waiting,
        secondary: q.total,
        meta: `${q.waiting} waiting / ${q.total} total`,
      })),
    },
    {
      id: "top_errors",
      type: "table",
      title: "Top error jobs",
      subtitle: "UBE + version by error count",
      points: errors.map((e) => ({
        label: `${e.ube}/${e.version}`,
        value: e.errors,
        secondary: Math.round(e.failureRate * 1000) / 10,
        meta: `${e.errors} errors · ${pct(e.failureRate)} fail`,
      })),
    },
    {
      id: "runtime_trend",
      type: "line",
      title: "Runtime trend (daily avg)",
      subtitle: "Average finished-job runtime",
      valueLabel: "sec",
      points: downsampleTrend(trends).map((t) => ({
        label: t.day.slice(5),
        value: t.avgRuntimeSeconds,
        secondary: t.errorCount,
        meta: `${t.jobCount} jobs`,
      })),
    },
    {
      id: "submit_heat",
      type: "bar",
      title: "Submit hour heat (UTC)",
      subtitle: "Early-morning warehouse window often congested",
      points: heat,
    },
    {
      id: "server_load",
      type: "bar",
      title: "Server load share",
      subtitle: "Redistribute before buying hardware",
      valueLabel: "jobs",
      points: servers.map((s) => ({
        label: s.server,
        value: s.jobs,
        meta: pct(s.share),
      })),
    },
  ];

  const insights: string[] = [];
  if (topServer && topServer.share >= 0.45) {
    insights.push(
      `${topServer.server} carries ${pct(topServer.share)} of executions — similar to Lucart’s ~50% single-server skew.`,
    );
  }
  const morning = heat.slice(4, 7).reduce((s, p) => s + p.value, 0);
  const totalHeat = heat.reduce((s, p) => s + p.value, 0) || 1;
  if (morning / totalHeat > 0.25) {
    insights.push(
      `${pct(morning / totalHeat)} of submits fall between 04:00–07:00 UTC — candidate window to shift away from warehouse ops.`,
    );
  }
  if (failures[0] && failures[0].failureRate >= 0.08) {
    insights.push(
      `${failures[0].ube} leads failures at ${pct(failures[0].failureRate)} (${failures[0].errors} errors).`,
    );
  }
  if (zeros[0] && zeros[0].share >= 0.15) {
    insights.push(
      `${zeros[0].ube} produces zero records on ${pct(zeros[0].share)} of runs — review for obsolete schedules.`,
    );
  }

  return {
    title: "JDE Batch Operations Dashboard",
    subtitle: "AI-designed KPIs from UBE history (F986110 / F986114-style)",
    generatedAt: new Date().toISOString(),
    model: "mock-scripted-planner",
    windowDays,
    kpis,
    charts,
    wiringNote: WIRING_NOTE,
    insights,
  };
}

function downsampleTrend(
  trends: { day: string; avgRuntimeSeconds: number; jobCount: number; errorCount: number }[],
): typeof trends {
  if (trends.length <= 30) return trends;
  const step = Math.ceil(trends.length / 30);
  return trends.filter((_, i) => i % step === 0 || i === trends.length - 1);
}

/**
 * Optional real-model path. Requires OPENAI_API_KEY (or DASHBOARD_MODEL_API_KEY).
 * Falls back to the mock planner on any failure or when no key is set.
 */
export async function designDashboard(
  rows: BatchJobRow[],
  options: DesignerOptions = {},
): Promise<DashboardSpec> {
  const useMock = options.useMock !== false;
  const apiKey =
    process.env.DASHBOARD_MODEL_API_KEY?.trim() ||
    process.env.OPENAI_API_KEY?.trim() ||
    "";

  if (useMock || !apiKey) {
    return designDashboardMock(rows, options);
  }

  try {
    const real = await designDashboardWithOpenAi(rows, apiKey, options);
    return real;
  } catch (err) {
    const mock = designDashboardMock(rows, options);
    mock.insights = [
      `Real model call failed (${err instanceof Error ? err.message : String(err)}); used mock planner.`,
      ...mock.insights,
    ];
    mock.model = "mock-scripted-planner (fallback)";
    return mock;
  }
}

async function designDashboardWithOpenAi(
  rows: BatchJobRow[],
  apiKey: string,
  options: DesignerOptions,
): Promise<DashboardSpec> {
  const base = designDashboardMock(rows, options);
  const summary = {
    totalJobs: rows.length,
    failureRate: overallFailureRate(rows),
    topFailures: failureRateByUbe(rows).slice(0, 5),
    queues: queueBacklog(rows),
    servers: serverLoad(rows),
    insightsSeed: base.insights,
  };

  const endpoint =
    process.env.DASHBOARD_MODEL_URL?.trim() ||
    "https://api.openai.com/v1/chat/completions";
  const model = process.env.DASHBOARD_MODEL?.trim() || "gpt-4o-mini";

  const res = await fetch(endpoint, {
    method: "POST",
    headers: {
      Authorization: `Bearer ${apiKey}`,
      "Content-Type": "application/json",
    },
    body: JSON.stringify({
      model,
      temperature: 0.2,
      messages: [
        {
          role: "system",
          content:
            "You refine a JDE batch-job dashboard. Reply with JSON only: {\"insights\": string[]} (3-6 short operational insights).",
        },
        {
          role: "user",
          content: JSON.stringify(summary),
        },
      ],
      response_format: { type: "json_object" },
    }),
  });

  if (!res.ok) {
    throw new Error(`model HTTP ${res.status}`);
  }

  const body = (await res.json()) as {
    choices?: { message?: { content?: string } }[];
  };
  const content = body.choices?.[0]?.message?.content;
  if (!content) throw new Error("empty model content");

  const parsed = JSON.parse(content) as { insights?: string[] };
  return {
    ...base,
    model: `openai:${model}`,
    insights:
      Array.isArray(parsed.insights) && parsed.insights.length > 0
        ? parsed.insights.map(String)
        : base.insights,
  };
}
