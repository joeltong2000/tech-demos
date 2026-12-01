import { createRng, intBetween, pick } from "./rng";
import type { BatchJobRow } from "../types";

/** Fixed anchor so regenerate always yields the same window ending "today" relative to seed day. */
export const GENERATOR_SEED = 20261028;
export const DEFAULT_WINDOW_DAYS = 60;

interface UbeProfile {
  name: string;
  versions: string[];
  /** Typical runtime seconds */
  baselineSeconds: number;
  /** Chance of Error status when finished */
  errorRate: number;
  /** Chance of producing zero records */
  zeroRecordRate: number;
  queues: string[];
}

const UBES: readonly UbeProfile[] = [
  {
    name: "R42565",
    versions: ["XJDE0001", "LUCART01"],
    baselineSeconds: 180,
    errorRate: 0.04,
    zeroRecordRate: 0.02,
    queues: ["QBATCH", "QBATCH2"],
  },
  {
    name: "R31410",
    versions: ["XJDE0001", "M30"],
    baselineSeconds: 420,
    errorRate: 0.06,
    zeroRecordRate: 0.08,
    queues: ["QBATCH", "QKERNEL"],
  },
  {
    name: "R3483",
    versions: ["XJDE0001"],
    baselineSeconds: 2400,
    errorRate: 0.03,
    zeroRecordRate: 0.01,
    queues: ["QBATCH3"],
  },
  {
    name: "R43500",
    versions: ["XJDE0001", "PUR01"],
    baselineSeconds: 95,
    errorRate: 0.05,
    zeroRecordRate: 0.12,
    queues: ["QBATCH", "QBATCH2"],
  },
  {
    name: "R09801",
    versions: ["XJDE0001", "POST01"],
    baselineSeconds: 600,
    errorRate: 0.02,
    zeroRecordRate: 0.0,
    queues: ["QBATCH", "QBATCH3"],
  },
  {
    name: "R470412",
    versions: ["XJDE0001"],
    baselineSeconds: 310,
    errorRate: 0.09,
    zeroRecordRate: 0.05,
    queues: ["QEDI"],
  },
  {
    name: "R41590",
    versions: ["XJDE0001", "INVCHK"],
    baselineSeconds: 140,
    errorRate: 0.07,
    zeroRecordRate: 0.15,
    queues: ["QBATCH2"],
  },
  {
    name: "R12855",
    versions: ["XJDE0001"],
    baselineSeconds: 900,
    errorRate: 0.03,
    zeroRecordRate: 0.2,
    queues: ["QBATCH3"],
  },
  {
    name: "R00460",
    versions: ["XJDE0001"],
    baselineSeconds: 45,
    errorRate: 0.01,
    zeroRecordRate: 0.25,
    queues: ["QBATCH"],
  },
  {
    name: "R76B0411",
    versions: ["BR01", "XJDE0001"],
    baselineSeconds: 520,
    errorRate: 0.1,
    zeroRecordRate: 0.04,
    queues: ["QBATCH", "QKERNEL"],
  },
  {
    name: "R49700",
    versions: ["WHSE01", "XJDE0001"],
    baselineSeconds: 260,
    errorRate: 0.08,
    zeroRecordRate: 0.03,
    queues: ["QBATCH", "QBATCH2", "QKERNEL"],
  },
  {
    name: "R31422",
    versions: ["XJDE0001"],
    baselineSeconds: 75,
    errorRate: 0.11,
    zeroRecordRate: 0.3,
    queues: ["QBATCH2"],
  },
];

const USERS = ["JDOE", "MBARTO", "MDEGIA", "SCHEDULER", "BATCHADM", "WAREHOUSE"] as const;
const SERVERS = ["JDEENT1", "JDEENT2", "JDEENT3"] as const;

function toIso(dayStartMs: number, secondsIntoDay: number): string {
  return new Date(dayStartMs + secondsIntoDay * 1000).toISOString();
}

export interface GenerateOptions {
  seed?: number;
  windowDays?: number;
  /** Inclusive end date (UTC midnight). Defaults to a fixed demo end date. */
  endDateUtc?: Date;
  /** Approximate jobs per day (before jitter). */
  jobsPerDay?: number;
}

/**
 * Deterministic ~60-day F986110/F986114-style batch history.
 * Biases: early-morning warehouse congestion, uneven server load (ENT1 heavy),
 * a few chronically erroring / zero-record UBEs — mirroring Lucart's findings.
 */
export function generateBatchHistory(options: GenerateOptions = {}): BatchJobRow[] {
  const seed = options.seed ?? GENERATOR_SEED;
  const windowDays = options.windowDays ?? DEFAULT_WINDOW_DAYS;
  const jobsPerDay = options.jobsPerDay ?? 85;
  const end =
    options.endDateUtc ??
    new Date(Date.UTC(2026, 9, 28)); // 2026-10-28 — matches INFOCUS blog update
  const rng = createRng(seed);

  const rows: BatchJobRow[] = [];
  let jobNumber = 8_500_000 + seed;

  for (let dayOffset = windowDays - 1; dayOffset >= 0; dayOffset--) {
    const dayMs = end.getTime() - dayOffset * 86_400_000;
    const dayOfWeek = new Date(dayMs).getUTCDay(); // 0=Sun
    const weekendFactor = dayOfWeek === 0 || dayOfWeek === 6 ? 0.45 : 1;
    const count = Math.max(
      8,
      Math.round(jobsPerDay * weekendFactor * (0.85 + rng() * 0.3)),
    );

    for (let i = 0; i < count; i++) {
      const ube = pick(rng, UBES);
      const version = pick(rng, ube.versions);
      const user = pick(rng, USERS);
      const queue = pick(rng, ube.queues);

      // Uneven server load: ~50% on JDEENT1 (Lucart-like finding)
      const serverRoll = rng();
      const server =
        serverRoll < 0.5 ? SERVERS[0]! : serverRoll < 0.78 ? SERVERS[1]! : SERVERS[2]!;

      // Early-morning warehouse congestion (04:00–07:00 UTC heavy)
      let submitSec: number;
      const rush = rng();
      if (rush < 0.35) {
        submitSec = intBetween(rng, 4 * 3600, 7 * 3600);
      } else if (rush < 0.55) {
        submitSec = intBetween(rng, 18 * 3600, 22 * 3600);
      } else {
        submitSec = intBetween(rng, 0, 86_399);
      }

      const waitSec = intBetween(rng, 5, queue === "QBATCH" && submitSec < 7 * 3600 ? 900 : 180);
      const isWaiting = rng() < 0.015; // small backlog still waiting

      let status: BatchJobRow["szStatus"];
      let start: string | null;
      let endTs: string | null;
      let runtime = 0;
      let records = 0;

      if (isWaiting) {
        status = "W";
        start = null;
        endTs = null;
      } else {
        const longRunner = rng() < 0.08;
        const runtimeFactor = longRunner ? 2.2 + rng() * 2.5 : 0.55 + rng() * 0.9;
        runtime = Math.max(3, Math.round(ube.baselineSeconds * runtimeFactor));
        start = toIso(dayMs, submitSec + waitSec);
        endTs = toIso(dayMs, submitSec + waitSec + runtime);

        if (rng() < ube.errorRate) {
          status = "E";
          records = intBetween(rng, 0, 40);
        } else {
          status = "D";
          if (rng() < ube.zeroRecordRate) {
            records = 0;
          } else {
            records = intBetween(rng, 12, 50_000);
          }
        }
      }

      jobNumber += 1;
      rows.push({
        mnJobNumber: jobNumber,
        szUBE: ube.name,
        szVersion: version,
        szUser: user,
        szQueue: queue,
        szServer: server,
        jdSubmit: toIso(dayMs, submitSec),
        jdStart: start,
        jdEnd: endTs,
        szStatus: status,
        mnRuntimeSeconds: runtime,
        mnRecords: records,
      });
    }
  }

  // Stable order: chronological by submit, then job number
  rows.sort((a, b) => {
    const t = a.jdSubmit.localeCompare(b.jdSubmit);
    return t !== 0 ? t : a.mnJobNumber - b.mnJobNumber;
  });

  // Re-number sequentially after sort for cleaner demos
  const base = 8_600_000;
  return rows.map((row, idx) => ({
    ...row,
    mnJobNumber: base + idx,
  }));
}

export function summarizeHistory(rows: BatchJobRow[]): {
  total: number;
  done: number;
  error: number;
  waiting: number;
  ubes: string[];
  windowStart: string;
  windowEnd: string;
} {
  let done = 0;
  let error = 0;
  let waiting = 0;
  const ubeSet = new Set<string>();
  for (const r of rows) {
    ubeSet.add(r.szUBE);
    if (r.szStatus === "D") done += 1;
    else if (r.szStatus === "E") error += 1;
    else waiting += 1;
  }
  return {
    total: rows.length,
    done,
    error,
    waiting,
    ubes: [...ubeSet].sort(),
    windowStart: rows[0]?.jdSubmit ?? "",
    windowEnd: rows[rows.length - 1]?.jdSubmit ?? "",
  };
}

/** Exported for tests / docs — known catalog size. */
export function ubeCatalogSize(): number {
  return UBES.length;
}
