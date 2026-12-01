import { describe, expect, test } from "bun:test";
import {
  DEFAULT_WINDOW_DAYS,
  GENERATOR_SEED,
  generateBatchHistory,
  summarizeHistory,
  ubeCatalogSize,
} from "../src/data/generator";

describe("generateBatchHistory", () => {
  test("is deterministic for the same seed", () => {
    const a = generateBatchHistory({ seed: GENERATOR_SEED });
    const b = generateBatchHistory({ seed: GENERATOR_SEED });
    expect(a.length).toBe(b.length);
    expect(a[0]).toEqual(b[0]);
    expect(a[a.length - 1]).toEqual(b[b.length - 1]);
    expect(a.map((r) => r.mnJobNumber)).toEqual(b.map((r) => r.mnJobNumber));
  });

  test("different seeds produce different sequences", () => {
    const a = generateBatchHistory({ seed: 1, windowDays: 10 });
    const b = generateBatchHistory({ seed: 2, windowDays: 10 });
    expect(a.length).toBeGreaterThan(0);
    expect(JSON.stringify(a.slice(0, 5))).not.toEqual(JSON.stringify(b.slice(0, 5)));
  });

  test("covers ~60 days with D/E/W statuses and required fields", () => {
    const rows = generateBatchHistory();
    const summary = summarizeHistory(rows);
    expect(summary.total).toBeGreaterThan(1000);
    expect(summary.done).toBeGreaterThan(0);
    expect(summary.error).toBeGreaterThan(0);
    expect(summary.waiting).toBeGreaterThan(0);
    expect(summary.ubes.length).toBe(ubeCatalogSize());
    expect(DEFAULT_WINDOW_DAYS).toBe(60);

    const first = rows[0]!;
    expect(first.mnJobNumber).toBeNumber();
    expect(first.szUBE).toMatch(/^R/);
    expect(first.szVersion.length).toBeGreaterThan(0);
    expect(first.szUser.length).toBeGreaterThan(0);
    expect(first.szQueue.length).toBeGreaterThan(0);
    expect(first.szServer).toMatch(/^JDEENT/);
    expect(["D", "E", "W"]).toContain(first.szStatus);
    expect(first.jdSubmit).toMatch(/^\d{4}-\d{2}-\d{2}T/);

    for (const r of rows) {
      if (r.szStatus === "W") {
        expect(r.jdStart).toBeNull();
        expect(r.jdEnd).toBeNull();
        expect(r.mnRuntimeSeconds).toBe(0);
      } else {
        expect(r.jdStart).toBeString();
        expect(r.jdEnd).toBeString();
        expect(r.mnRuntimeSeconds).toBeGreaterThan(0);
      }
    }
  });

  test("skews load toward JDEENT1", () => {
    const rows = generateBatchHistory();
    const counts = new Map<string, number>();
    for (const r of rows) {
      counts.set(r.szServer, (counts.get(r.szServer) ?? 0) + 1);
    }
    const ent1 = counts.get("JDEENT1") ?? 0;
    expect(ent1 / rows.length).toBeGreaterThan(0.4);
  });
});
