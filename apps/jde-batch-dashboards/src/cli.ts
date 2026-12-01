import { mkdir } from "node:fs/promises";
import { join } from "node:path";
import { generateBatchHistory, summarizeHistory } from "./data/generator";
import { designDashboard } from "./designer/planner";
import { buildAisResponse, ORCH_NAME } from "./orchestrator/ais";
import { renderDashboardHtml } from "./renderer/html";
import type { BatchJobRow, DashboardSpec } from "./types";

const ROOT = join(import.meta.dir, "..");
const OUT = join(ROOT, "output");

async function ensureOut(): Promise<void> {
  await mkdir(OUT, { recursive: true });
}

async function writeJson(path: string, data: unknown): Promise<void> {
  await Bun.write(path, JSON.stringify(data, null, 2) + "\n");
}

async function cmdGenerate(): Promise<BatchJobRow[]> {
  await ensureOut();
  const rows = generateBatchHistory();
  const path = join(OUT, "job-history.json");
  await writeJson(path, rows);
  const summary = summarizeHistory(rows);
  console.log(`Generated ${summary.total} jobs → ${path}`);
  console.log(
    `  D=${summary.done} E=${summary.error} W=${summary.waiting} UBEs=${summary.ubes.length}`,
  );
  console.log(`  window ${summary.windowStart} → ${summary.windowEnd}`);
  return rows;
}

async function loadHistory(): Promise<BatchJobRow[]> {
  const path = join(OUT, "job-history.json");
  const file = Bun.file(path);
  if (await file.exists()) {
    return (await file.json()) as BatchJobRow[];
  }
  return cmdGenerate();
}

async function fetchFromOrchestrator(baseUrl: string): Promise<BatchJobRow[]> {
  const url = `${baseUrl.replace(/\/$/, "")}/jderest/v2/orchestrator/${ORCH_NAME}`;
  const res = await fetch(url, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({}),
  });
  if (!res.ok) {
    throw new Error(`Orchestrator ${res.status} from ${url}`);
  }
  const body = (await res.json()) as {
    ORCH_BatchJobHistory?: { JobHistory?: BatchJobRow[] };
  };
  const rows = body.ORCH_BatchJobHistory?.JobHistory;
  if (!rows?.length) {
    throw new Error("Orchestrator returned no JobHistory rows");
  }
  return rows;
}

async function cmdDesign(rows?: BatchJobRow[]): Promise<DashboardSpec> {
  await ensureOut();
  const history = rows ?? (await loadHistory());
  const useMock = process.env.DASHBOARD_USE_REAL_MODEL !== "1";
  const spec = await designDashboard(history, { useMock });
  const path = join(OUT, "dashboard-spec.json");
  await writeJson(path, spec);
  console.log(`Dashboard spec (${spec.model}) → ${path}`);
  console.log(`  ${spec.kpis.length} KPIs, ${spec.charts.length} charts`);
  return spec;
}

async function cmdRender(spec?: DashboardSpec): Promise<string> {
  await ensureOut();
  let resolved = spec;
  if (!resolved) {
    const path = join(OUT, "dashboard-spec.json");
    const file = Bun.file(path);
    if (!(await file.exists())) {
      resolved = await cmdDesign();
    } else {
      resolved = (await file.json()) as DashboardSpec;
    }
  }
  const html = renderDashboardHtml(resolved);
  const outPath = join(OUT, "dashboard.html");
  await Bun.write(outPath, html);
  console.log(`Rendered dashboard → ${outPath}`);
  return outPath;
}

/**
 * Full offline happy path:
 * generate → AIS-shaped snapshot → design → render.
 * If ORCH_URL is set, pull history from the mock orchestrator instead.
 */
async function cmdDemo(): Promise<void> {
  await ensureOut();
  let rows: BatchJobRow[];
  const orchUrl = process.env.ORCH_URL?.trim();

  if (orchUrl) {
    console.log(`Fetching history from orchestrator ${orchUrl} …`);
    rows = await fetchFromOrchestrator(orchUrl);
    await writeJson(join(OUT, "job-history.json"), rows);
  } else {
    rows = await cmdGenerate();
  }

  const ais = buildAisResponse(rows);
  await writeJson(join(OUT, "ais-orchestration-response.json"), ais);
  console.log(`AIS-shaped snapshot → ${join(OUT, "ais-orchestration-response.json")}`);

  const spec = await cmdDesign(rows);
  const htmlPath = await cmdRender(spec);
  console.log("\nDemo complete.");
  console.log(`Open: ${htmlPath}`);
  console.log(`Or serve: bun run orch   then ORCH_URL=http://localhost:9410 bun run demo`);
}

async function main(): Promise<void> {
  const cmd = process.argv[2] ?? "demo";
  switch (cmd) {
    case "generate":
      await cmdGenerate();
      break;
    case "design":
      await cmdDesign();
      break;
    case "render":
      await cmdRender();
      break;
    case "demo":
      await cmdDemo();
      break;
    default:
      console.error(`Unknown command: ${cmd}`);
      console.error("Usage: bun run src/cli.ts [generate|design|render|demo]");
      process.exit(1);
  }
}

await main();
