import type { BatchJobRow, ChartSeriesPoint } from "../types";

export interface FailureRateByUbe {
  ube: string;
  total: number;
  errors: number;
  failureRate: number;
}

export interface LongRunnerRow {
  jobNumber: number;
  ube: string;
  version: string;
  runtimeSeconds: number;
  baselineMedian: number;
  ratio: number;
  server: string;
}

export interface QueueBacklogPoint {
  queue: string;
  waiting: number;
  done: number;
  error: number;
  total: number;
}

export interface TopErrorJob {
  ube: string;
  version: string;
  errors: number;
  total: number;
  failureRate: number;
}

export interface RuntimeTrendPoint {
  day: string;
  avgRuntimeSeconds: number;
  jobCount: number;
  errorCount: number;
}

export interface ServerLoadPoint {
  server: string;
  jobs: number;
  share: number;
}

function finished(rows: BatchJobRow[]): BatchJobRow[] {
  return rows.filter((r) => r.szStatus === "D" || r.szStatus === "E");
}

function median(values: number[]): number {
  if (values.length === 0) return 0;
  const sorted = [...values].sort((a, b) => a - b);
  const mid = Math.floor(sorted.length / 2);
  if (sorted.length % 2 === 0) {
    return (sorted[mid - 1]! + sorted[mid]!) / 2;
  }
  return sorted[mid]!;
}

export function failureRateByUbe(rows: BatchJobRow[]): FailureRateByUbe[] {
  const map = new Map<string, { total: number; errors: number }>();
  for (const r of finished(rows)) {
    const cur = map.get(r.szUBE) ?? { total: 0, errors: 0 };
    cur.total += 1;
    if (r.szStatus === "E") cur.errors += 1;
    map.set(r.szUBE, cur);
  }
  return [...map.entries()]
    .map(([ube, v]) => ({
      ube,
      total: v.total,
      errors: v.errors,
      failureRate: v.total === 0 ? 0 : v.errors / v.total,
    }))
    .sort((a, b) => b.failureRate - a.failureRate || b.errors - a.errors);
}

export function ubeBaselineMedian(rows: BatchJobRow[]): Map<string, number> {
  const byUbe = new Map<string, number[]>();
  for (const r of finished(rows)) {
    const list = byUbe.get(r.szUBE) ?? [];
    list.push(r.mnRuntimeSeconds);
    byUbe.set(r.szUBE, list);
  }
  const out = new Map<string, number>();
  for (const [ube, values] of byUbe) {
    out.set(ube, median(values));
  }
  return out;
}

/** Jobs whose runtime exceeds `ratioThreshold` × UBE median (default 2×). */
export function longRunnersVsBaseline(
  rows: BatchJobRow[],
  ratioThreshold = 2,
  limit = 15,
): LongRunnerRow[] {
  const baselines = ubeBaselineMedian(rows);
  const out: LongRunnerRow[] = [];
  for (const r of finished(rows)) {
    const baseline = baselines.get(r.szUBE) ?? r.mnRuntimeSeconds;
    if (baseline <= 0) continue;
    const ratio = r.mnRuntimeSeconds / baseline;
    if (ratio >= ratioThreshold) {
      out.push({
        jobNumber: r.mnJobNumber,
        ube: r.szUBE,
        version: r.szVersion,
        runtimeSeconds: r.mnRuntimeSeconds,
        baselineMedian: baseline,
        ratio,
        server: r.szServer,
      });
    }
  }
  return out.sort((a, b) => b.ratio - a.ratio).slice(0, limit);
}

export function queueBacklog(rows: BatchJobRow[]): QueueBacklogPoint[] {
  const map = new Map<string, QueueBacklogPoint>();
  for (const r of rows) {
    const cur = map.get(r.szQueue) ?? {
      queue: r.szQueue,
      waiting: 0,
      done: 0,
      error: 0,
      total: 0,
    };
    cur.total += 1;
    if (r.szStatus === "W") cur.waiting += 1;
    else if (r.szStatus === "D") cur.done += 1;
    else cur.error += 1;
    map.set(r.szQueue, cur);
  }
  return [...map.values()].sort((a, b) => b.waiting - a.waiting || b.total - a.total);
}

export function topErrorJobs(rows: BatchJobRow[], limit = 10): TopErrorJob[] {
  const map = new Map<string, { errors: number; total: number; ube: string; version: string }>();
  for (const r of finished(rows)) {
    const key = `${r.szUBE}|${r.szVersion}`;
    const cur = map.get(key) ?? { errors: 0, total: 0, ube: r.szUBE, version: r.szVersion };
    cur.total += 1;
    if (r.szStatus === "E") cur.errors += 1;
    map.set(key, cur);
  }
  return [...map.values()]
    .filter((v) => v.errors > 0)
    .map((v) => ({
      ube: v.ube,
      version: v.version,
      errors: v.errors,
      total: v.total,
      failureRate: v.errors / v.total,
    }))
    .sort((a, b) => b.errors - a.errors || b.failureRate - a.failureRate)
    .slice(0, limit);
}

export function runtimeTrends(rows: BatchJobRow[]): RuntimeTrendPoint[] {
  const map = new Map<string, { runtimes: number[]; errors: number; jobs: number }>();
  for (const r of rows) {
    const day = r.jdSubmit.slice(0, 10);
    const cur = map.get(day) ?? { runtimes: [], errors: 0, jobs: 0 };
    cur.jobs += 1;
    if (r.szStatus === "E") cur.errors += 1;
    if (r.szStatus === "D" || r.szStatus === "E") {
      cur.runtimes.push(r.mnRuntimeSeconds);
    }
    map.set(day, cur);
  }
  return [...map.entries()]
    .sort(([a], [b]) => a.localeCompare(b))
    .map(([day, v]) => ({
      day,
      avgRuntimeSeconds:
        v.runtimes.length === 0
          ? 0
          : Math.round(v.runtimes.reduce((s, n) => s + n, 0) / v.runtimes.length),
      jobCount: v.jobs,
      errorCount: v.errors,
    }));
}

export function serverLoad(rows: BatchJobRow[]): ServerLoadPoint[] {
  const map = new Map<string, number>();
  for (const r of rows) {
    map.set(r.szServer, (map.get(r.szServer) ?? 0) + 1);
  }
  const total = rows.length || 1;
  return [...map.entries()]
    .map(([server, jobs]) => ({ server, jobs, share: jobs / total }))
    .sort((a, b) => b.jobs - a.jobs);
}

export function zeroRecordJobs(rows: BatchJobRow[]): { ube: string; count: number; share: number }[] {
  const map = new Map<string, { zero: number; total: number }>();
  for (const r of finished(rows)) {
    const cur = map.get(r.szUBE) ?? { zero: 0, total: 0 };
    cur.total += 1;
    if (r.mnRecords === 0) cur.zero += 1;
    map.set(r.szUBE, cur);
  }
  return [...map.entries()]
    .map(([ube, v]) => ({
      ube,
      count: v.zero,
      share: v.total === 0 ? 0 : v.zero / v.total,
    }))
    .filter((x) => x.count > 0)
    .sort((a, b) => b.share - a.share);
}

export function hourlySubmitHeat(rows: BatchJobRow[]): ChartSeriesPoint[] {
  const hours = Array.from({ length: 24 }, () => 0);
  for (const r of rows) {
    const h = new Date(r.jdSubmit).getUTCHours();
    hours[h] = (hours[h] ?? 0) + 1;
  }
  return hours.map((value, hour) => ({
    label: `${String(hour).padStart(2, "0")}:00`,
    value,
  }));
}

export function overallFailureRate(rows: BatchJobRow[]): number {
  const f = finished(rows);
  if (f.length === 0) return 0;
  return f.filter((r) => r.szStatus === "E").length / f.length;
}
