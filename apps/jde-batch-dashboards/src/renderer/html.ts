import type {
  ChartSeriesPoint,
  DashboardChart,
  DashboardKpi,
  DashboardSpec,
} from "../types";

function esc(s: string): string {
  return s
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;");
}

function toneClass(tone: DashboardKpi["tone"]): string {
  switch (tone) {
    case "ok":
      return "tone-ok";
    case "warn":
      return "tone-warn";
    case "bad":
      return "tone-bad";
    case "info":
      return "tone-info";
    default: {
      const _exhaustive: never = tone;
      return _exhaustive;
    }
  }
}

function maxValue(points: ChartSeriesPoint[]): number {
  let m = 0;
  for (const p of points) {
    m = Math.max(m, p.value, p.secondary ?? 0);
  }
  return m || 1;
}

function renderBarChart(chart: DashboardChart): string {
  const max = maxValue(chart.points);
  const bars = chart.points
    .map((p) => {
      const h = Math.max(2, Math.round((p.value / max) * 100));
      return `<div class="bar-col" title="${esc(p.meta ?? String(p.value))}">
        <div class="bar-track"><div class="bar-fill" style="height:${h}%"></div></div>
        <div class="bar-val">${esc(String(p.value))}</div>
        <div class="bar-label">${esc(p.label)}</div>
      </div>`;
    })
    .join("");
  return `<div class="chart-bars">${bars}</div>`;
}

function renderHBarChart(chart: DashboardChart): string {
  const max = maxValue(chart.points);
  const rows = chart.points
    .map((p) => {
      const w = Math.max(2, Math.round((p.value / max) * 100));
      return `<div class="hbar-row">
        <div class="hbar-label">${esc(p.label)}</div>
        <div class="hbar-track"><div class="hbar-fill" style="width:${w}%"></div></div>
        <div class="hbar-val">${esc(String(p.value))}${chart.valueLabel ? esc(chart.valueLabel) : ""}</div>
      </div>`;
    })
    .join("");
  return `<div class="chart-hbars">${rows}</div>`;
}

function renderLineChart(chart: DashboardChart): string {
  const pts = chart.points;
  if (pts.length === 0) return `<p class="empty">No data</p>`;
  const max = Math.max(...pts.map((p) => p.value), 1);
  const min = Math.min(...pts.map((p) => p.value), 0);
  const span = Math.max(max - min, 1);
  const w = 600;
  const h = 160;
  const coords = pts.map((p, i) => {
    const x = pts.length === 1 ? w / 2 : (i / (pts.length - 1)) * w;
    const y = h - ((p.value - min) / span) * (h - 16) - 8;
    return `${x.toFixed(1)},${y.toFixed(1)}`;
  });
  const polyline = coords.join(" ");
  const labels = pts
    .filter((_, i) => i % Math.ceil(pts.length / 6) === 0 || i === pts.length - 1)
    .map((p) => `<span>${esc(p.label)}</span>`)
    .join("");
  return `<div class="chart-line">
    <svg viewBox="0 0 ${w} ${h}" preserveAspectRatio="none" role="img" aria-label="${esc(chart.title)}">
      <polyline fill="none" stroke="var(--accent)" stroke-width="3" points="${polyline}" />
    </svg>
    <div class="line-labels">${labels}</div>
  </div>`;
}

function renderTableChart(chart: DashboardChart): string {
  const rows = chart.points
    .map(
      (p) => `<tr>
      <td>${esc(p.label)}</td>
      <td class="num">${esc(String(p.value))}</td>
      <td>${esc(p.meta ?? "")}</td>
    </tr>`,
    )
    .join("");
  return `<div class="chart-table-wrap"><table class="chart-table">
    <thead><tr><th>Item</th><th>Value</th><th>Detail</th></tr></thead>
    <tbody>${rows || `<tr><td colspan="3">No rows</td></tr>`}</tbody>
  </table></div>`;
}

function renderChartBody(chart: DashboardChart): string {
  switch (chart.type) {
    case "bar":
      return renderBarChart(chart);
    case "hbar":
      return renderHBarChart(chart);
    case "line":
      return renderLineChart(chart);
    case "table":
      return renderTableChart(chart);
    default: {
      const _exhaustive: never = chart.type;
      return _exhaustive;
    }
  }
}

function renderKpis(kpis: DashboardKpi[]): string {
  return kpis
    .map(
      (k) => `<div class="kpi ${toneClass(k.tone)}" data-kpi-id="${esc(k.id)}">
      <div class="kpi-label">${esc(k.label)}</div>
      <div class="kpi-value">${esc(k.value)}${k.unit ? `<span class="kpi-unit">${esc(k.unit)}</span>` : ""}</div>
      ${k.detail ? `<div class="kpi-detail">${esc(k.detail)}</div>` : ""}
    </div>`,
    )
    .join("");
}

function renderCharts(charts: DashboardChart[]): string {
  return charts
    .map(
      (c) => `<section class="panel" data-chart-id="${esc(c.id)}">
      <header class="panel-head">
        <h2>${esc(c.title)}</h2>
        ${c.subtitle ? `<p>${esc(c.subtitle)}</p>` : ""}
      </header>
      ${renderChartBody(c)}
    </section>`,
    )
    .join("");
}

/** Build a single static HTML document suitable for an E1 Classic Page iframe. */
export function renderDashboardHtml(spec: DashboardSpec): string {
  const insights = spec.insights.map((i) => `<li>${esc(i)}</li>`).join("");

  return `<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width, initial-scale=1" />
<title>${esc(spec.title)}</title>
<style>
  :root {
    --bg0: #0f1c24;
    --bg1: #152833;
    --bg2: #1c3442;
    --ink: #e7f0f4;
    --muted: #8aa3b0;
    --line: rgba(231, 240, 244, 0.12);
    --accent: #3db8a0;
    --accent-dim: rgba(61, 184, 160, 0.18);
    --ok: #3db870;
    --warn: #d4a017;
    --bad: #e05a4f;
    --info: #4aa3d9;
    --font-display: "Trebuchet MS", "Lucida Grande", "Segoe UI", sans-serif;
    --font-body: "Lucida Grande", "Segoe UI", Tahoma, sans-serif;
  }
  * { box-sizing: border-box; }
  html, body {
    margin: 0;
    padding: 0;
    background:
      radial-gradient(1200px 600px at 10% -10%, rgba(61,184,160,0.16), transparent 55%),
      radial-gradient(900px 500px at 100% 0%, rgba(74,163,217,0.12), transparent 50%),
      linear-gradient(165deg, var(--bg0), var(--bg1) 45%, #101a20);
    color: var(--ink);
    font-family: var(--font-body);
    font-size: 14px;
    line-height: 1.45;
    min-height: 100%;
  }
  body {
    padding: 20px 22px 36px;
  }
  .shell {
    max-width: 1180px;
    margin: 0 auto;
  }
  .hero {
    display: grid;
    gap: 8px;
    margin-bottom: 22px;
    padding-bottom: 18px;
    border-bottom: 1px solid var(--line);
  }
  .brand {
    font-family: var(--font-display);
    font-size: 13px;
    letter-spacing: 0.14em;
    text-transform: uppercase;
    color: var(--accent);
    font-weight: 700;
  }
  h1 {
    margin: 0;
    font-family: var(--font-display);
    font-size: clamp(1.55rem, 2.4vw, 2rem);
    font-weight: 700;
    letter-spacing: -0.02em;
  }
  .subtitle { margin: 0; color: var(--muted); max-width: 62ch; }
  .meta {
    display: flex;
    flex-wrap: wrap;
    gap: 10px 18px;
    color: var(--muted);
    font-size: 12px;
  }
  .meta code {
    background: var(--accent-dim);
    color: var(--accent);
    padding: 2px 7px;
    border-radius: 4px;
    font-size: 11px;
  }
  .kpis {
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(150px, 1fr));
    gap: 12px;
    margin-bottom: 22px;
  }
  .kpi {
    background: linear-gradient(180deg, var(--bg2), rgba(28,52,66,0.65));
    border: 1px solid var(--line);
    border-left-width: 3px;
    border-radius: 8px;
    padding: 12px 14px;
  }
  .kpi.tone-ok { border-left-color: var(--ok); }
  .kpi.tone-warn { border-left-color: var(--warn); }
  .kpi.tone-bad { border-left-color: var(--bad); }
  .kpi.tone-info { border-left-color: var(--info); }
  .kpi-label { color: var(--muted); font-size: 11px; text-transform: uppercase; letter-spacing: 0.06em; }
  .kpi-value { font-family: var(--font-display); font-size: 1.65rem; font-weight: 700; margin-top: 4px; }
  .kpi-unit { font-size: 0.9rem; margin-left: 2px; color: var(--muted); font-weight: 600; }
  .kpi-detail { color: var(--muted); font-size: 12px; margin-top: 4px; }
  .grid {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 14px;
  }
  @media (max-width: 860px) {
    .grid { grid-template-columns: 1fr; }
  }
  .panel {
    background: rgba(21, 40, 51, 0.88);
    border: 1px solid var(--line);
    border-radius: 10px;
    padding: 14px 14px 16px;
    min-height: 220px;
  }
  .panel-head h2 {
    margin: 0;
    font-family: var(--font-display);
    font-size: 1.05rem;
  }
  .panel-head p {
    margin: 4px 0 12px;
    color: var(--muted);
    font-size: 12px;
  }
  .chart-bars {
    display: flex;
    align-items: flex-end;
    gap: 6px;
    height: 170px;
    overflow-x: auto;
    padding-top: 8px;
  }
  .bar-col {
    flex: 1 0 36px;
    display: flex;
    flex-direction: column;
    align-items: center;
    height: 100%;
  }
  .bar-track {
    flex: 1;
    width: 100%;
    max-width: 28px;
    background: rgba(255,255,255,0.05);
    border-radius: 4px 4px 0 0;
    display: flex;
    align-items: flex-end;
  }
  .bar-fill {
    width: 100%;
    background: linear-gradient(180deg, #5ed0ba, var(--accent));
    border-radius: 4px 4px 0 0;
    min-height: 2px;
  }
  .bar-val { font-size: 10px; color: var(--muted); margin-top: 4px; }
  .bar-label { font-size: 9px; color: var(--muted); text-align: center; max-width: 48px; overflow: hidden; text-overflow: ellipsis; }
  .chart-hbars { display: grid; gap: 8px; }
  .hbar-row {
    display: grid;
    grid-template-columns: 88px 1fr 52px;
    gap: 8px;
    align-items: center;
  }
  .hbar-label { font-size: 12px; color: var(--ink); }
  .hbar-track {
    height: 12px;
    background: rgba(255,255,255,0.06);
    border-radius: 999px;
    overflow: hidden;
  }
  .hbar-fill {
    height: 100%;
    background: linear-gradient(90deg, var(--accent), #4aa3d9);
    border-radius: 999px;
  }
  .hbar-val { font-size: 12px; color: var(--muted); text-align: right; }
  .chart-line svg {
    width: 100%;
    height: 160px;
    background: rgba(0,0,0,0.15);
    border-radius: 6px;
  }
  .line-labels {
    display: flex;
    justify-content: space-between;
    margin-top: 6px;
    color: var(--muted);
    font-size: 11px;
  }
  .chart-table-wrap { overflow: auto; max-height: 240px; }
  .chart-table {
    width: 100%;
    border-collapse: collapse;
    font-size: 12px;
  }
  .chart-table th, .chart-table td {
    text-align: left;
    padding: 7px 8px;
    border-bottom: 1px solid var(--line);
  }
  .chart-table th { color: var(--muted); font-weight: 600; font-size: 11px; text-transform: uppercase; letter-spacing: 0.04em; }
  .chart-table .num { font-variant-numeric: tabular-nums; }
  .insights {
    margin: 18px 0 14px;
    background: var(--accent-dim);
    border: 1px solid rgba(61,184,160,0.35);
    border-radius: 10px;
    padding: 14px 16px;
  }
  .insights h2 {
    margin: 0 0 8px;
    font-family: var(--font-display);
    font-size: 1rem;
  }
  .insights ul { margin: 0; padding-left: 18px; }
  .insights li { margin: 4px 0; }
  .wiring {
    margin-top: 8px;
    padding: 12px 14px;
    border: 1px dashed var(--line);
    border-radius: 8px;
    color: var(--muted);
    font-size: 12px;
  }
  .wiring strong { color: var(--ink); }
  .empty { color: var(--muted); }
</style>
</head>
<body>
  <div class="shell">
    <header class="hero">
      <div class="brand">EnterpriseOne · Batch Ops</div>
      <h1>${esc(spec.title)}</h1>
      <p class="subtitle">${esc(spec.subtitle)}</p>
      <div class="meta">
        <span>Window: <strong>${spec.windowDays} days</strong></span>
        <span>Model: <code>${esc(spec.model)}</code></span>
        <span>Generated: ${esc(spec.generatedAt)}</span>
      </div>
    </header>

    <div class="kpis">${renderKpis(spec.kpis)}</div>

    <section class="insights">
      <h2>Planner insights</h2>
      <ul>${insights}</ul>
    </section>

    <div class="grid">${renderCharts(spec.charts)}</div>

    <aside class="wiring">
      <strong>Wiring to a real Orchestrator:</strong> ${esc(spec.wiringNote)}
    </aside>
  </div>
</body>
</html>
`;
}

/** Sanity helpers for tests — extract chart/kpi ids from HTML. */
export function extractDataIds(html: string, attr: "data-kpi-id" | "data-chart-id"): string[] {
  const re = new RegExp(`${attr}="([^"]+)"`, "g");
  const out: string[] = [];
  let m: RegExpExecArray | null;
  while ((m = re.exec(html)) !== null) {
    out.push(m[1]!);
  }
  return out;
}
