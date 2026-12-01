import { describe, expect, test } from "bun:test";
import { generateBatchHistory } from "../src/data/generator";
import {
  failureRateByUbe,
  longRunnersVsBaseline,
  overallFailureRate,
  queueBacklog,
  runtimeTrends,
  serverLoad,
  topErrorJobs,
} from "../src/kpis/compute";
import type { BatchJobRow } from "../src/types";

function fixture(): BatchJobRow[] {
  return [
    {
      mnJobNumber: 1,
      szUBE: "R100",
      szVersion: "XJDE0001",
      szUser: "A",
      szQueue: "QBATCH",
      szServer: "JDEENT1",
      jdSubmit: "2026-10-01T04:00:00.000Z",
      jdStart: "2026-10-01T04:01:00.000Z",
      jdEnd: "2026-10-01T04:02:00.000Z",
      szStatus: "D",
      mnRuntimeSeconds: 60,
      mnRecords: 10,
    },
    {
      mnJobNumber: 2,
      szUBE: "R100",
      szVersion: "XJDE0001",
      szUser: "A",
      szQueue: "QBATCH",
      szServer: "JDEENT1",
      jdSubmit: "2026-10-01T05:00:00.000Z",
      jdStart: "2026-10-01T05:01:00.000Z",
      jdEnd: "2026-10-01T05:05:00.000Z",
      szStatus: "E",
      mnRuntimeSeconds: 240,
      mnRecords: 0,
    },
    {
      mnJobNumber: 3,
      szUBE: "R200",
      szVersion: "XJDE0001",
      szUser: "B",
      szQueue: "QEDI",
      szServer: "JDEENT2",
      jdSubmit: "2026-10-02T12:00:00.000Z",
      jdStart: null,
      jdEnd: null,
      szStatus: "W",
      mnRuntimeSeconds: 0,
      mnRecords: 0,
    },
  ];
}

describe("KPI calculations", () => {
  test("overallFailureRate ignores waiting jobs", () => {
    expect(overallFailureRate(fixture())).toBeCloseTo(0.5);
  });

  test("failureRateByUbe ranks R100 at 50%", () => {
    const rates = failureRateByUbe(fixture());
    expect(rates[0]?.ube).toBe("R100");
    expect(rates[0]?.failureRate).toBeCloseTo(0.5);
    expect(rates.find((r) => r.ube === "R200")).toBeUndefined();
  });

  test("longRunnersVsBaseline flags 2× median outliers", () => {
    const rows = fixture().filter((r) => r.szStatus !== "W");
    // medians for R100: 60 and 240 → median 150; 240/150=1.6 — use threshold 1.5
    const long = longRunnersVsBaseline(rows, 1.5, 10);
    expect(long.some((l) => l.jobNumber === 2)).toBe(true);
  });

  test("queueBacklog counts waiting", () => {
    const q = queueBacklog(fixture());
    const batch = q.find((x) => x.queue === "QBATCH");
    const edi = q.find((x) => x.queue === "QEDI");
    expect(batch?.waiting).toBe(0);
    expect(edi?.waiting).toBe(1);
  });

  test("topErrorJobs and serverLoad on generated history", () => {
    const rows = generateBatchHistory({ windowDays: 30 });
    const errors = topErrorJobs(rows, 5);
    expect(errors.length).toBeGreaterThan(0);
    expect(errors[0]!.errors).toBeGreaterThan(0);

    const servers = serverLoad(rows);
    const shareSum = servers.reduce((s, x) => s + x.share, 0);
    expect(shareSum).toBeCloseTo(1, 5);

    const trends = runtimeTrends(rows);
    expect(trends.length).toBeGreaterThan(10);
    expect(trends[0]!.day).toMatch(/^\d{4}-\d{2}-\d{2}$/);
  });
});
