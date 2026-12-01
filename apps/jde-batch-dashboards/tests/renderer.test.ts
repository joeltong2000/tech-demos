import { describe, expect, test } from "bun:test";
import { generateBatchHistory } from "../src/data/generator";
import { designDashboardMock } from "../src/designer/planner";
import { buildAisResponse, ORCH_NAME } from "../src/orchestrator/ais";
import { extractDataIds, renderDashboardHtml } from "../src/renderer/html";

describe("spec → HTML rendering", () => {
  test("emits iframe-friendly HTML with KPIs and charts from mock planner", () => {
    const rows = generateBatchHistory({ windowDays: 14, jobsPerDay: 40 });
    const spec = designDashboardMock(rows, { windowDays: 14 });
    const html = renderDashboardHtml(spec);

    expect(html.startsWith("<!DOCTYPE html>")).toBe(true);
    expect(html).toContain(spec.title);
    expect(html).toContain("Wiring to a real Orchestrator");
    expect(html).toContain("EnterpriseOne · Batch Ops");

    const kpiIds = extractDataIds(html, "data-kpi-id");
    const chartIds = extractDataIds(html, "data-chart-id");
    expect(kpiIds).toEqual(spec.kpis.map((k) => k.id));
    expect(chartIds).toEqual(spec.charts.map((c) => c.id));

    expect(kpiIds).toContain("failure_rate");
    expect(chartIds).toContain("failure_by_ube");
    expect(chartIds).toContain("runtime_trend");
    expect(chartIds).toContain("queue_backlog");
    expect(chartIds).toContain("top_errors");
  });

  test("escapes untrusted text in titles", () => {
    const rows = generateBatchHistory({ windowDays: 5, jobsPerDay: 20 });
    const spec = designDashboardMock(rows, { windowDays: 5 });
    spec.title = `Batch <script>alert(1)</script> & "ops"`;
    const html = renderDashboardHtml(spec);
    expect(html).toContain("Batch &lt;script&gt;alert(1)&lt;/script&gt; &amp; &quot;ops&quot;");
    expect(html).not.toContain("<script>alert(1)</script>");
  });
});

describe("AIS orchestration shape", () => {
  test("buildAisResponse wraps JobHistory like AIS", () => {
    const rows = generateBatchHistory({ windowDays: 3, jobsPerDay: 20 });
    const ais = buildAisResponse(rows, { status: "E", limit: 5 });
    expect(ais.jde__status).toBe("SUCCESS");
    expect(ais[ORCH_NAME]?.mnRowCount).toBeLessThanOrEqual(5);
    expect(ais[ORCH_NAME]?.JobHistory.every((r) => r.szStatus === "E")).toBe(true);
  });
});
