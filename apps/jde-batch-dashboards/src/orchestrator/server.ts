import { generateBatchHistory, summarizeHistory } from "../data/generator";
import type { AisOrchestrationResponse, BatchJobRow } from "../types";
import { ORCH_NAME, buildAisResponse } from "./ais";

const PORT = Number(process.env.ORCH_PORT ?? 9410);

let cached: BatchJobRow[] | null = null;

function getHistory(): BatchJobRow[] {
  if (!cached) {
    cached = generateBatchHistory();
  }
  return cached;
}

function json(data: unknown, status = 200): Response {
  return new Response(JSON.stringify(data, null, 2), {
    status,
    headers: {
      "Content-Type": "application/json",
      "Access-Control-Allow-Origin": "*",
      "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
      "Access-Control-Allow-Headers": "Content-Type, Authorization",
    },
  });
}

function notFound(message: string): Response {
  return json(
    {
      jde__status: "ERROR",
      jde__startTimestamp: new Date().toISOString(),
      jde__endTimestamp: new Date().toISOString(),
      jde__serverExecutionSeconds: 0,
      jde__simpleMessage: message,
      OrchestrationException: {
        ExceptionId: "ORCH-404",
        Message: message,
      },
    } satisfies AisOrchestrationResponse,
    404,
  );
}

async function handleOrch(req: Request, name: string): Promise<Response> {
  if (name !== ORCH_NAME) {
    return notFound(`Unknown orchestration: ${name}`);
  }

  let body: Record<string, unknown> = {};
  if (req.method === "POST") {
    try {
      body = (await req.json()) as Record<string, unknown>;
    } catch {
      body = {};
    }
  }

  const url = new URL(req.url);
  const ube = String(body.szUBE ?? url.searchParams.get("szUBE") ?? "");
  const status = String(body.szStatus ?? url.searchParams.get("szStatus") ?? "");
  const limitRaw = body.mnLimit ?? url.searchParams.get("mnLimit");
  const limit = limitRaw != null && limitRaw !== "" ? Number(limitRaw) : undefined;

  const rows = getHistory();
  return json(
    buildAisResponse(rows, {
      ube: ube || undefined,
      status: status || undefined,
      limit: Number.isFinite(limit) ? limit : undefined,
    }),
  );
}

const server = Bun.serve({
  port: PORT,
  async fetch(req) {
    const url = new URL(req.url);

    if (req.method === "OPTIONS") {
      return json({ ok: true });
    }

    if (url.pathname === "/" || url.pathname === "/health") {
      const summary = summarizeHistory(getHistory());
      return json({
        service: "mock-jde-ais-orchestrator",
        orchestration: ORCH_NAME,
        endpoints: {
          invoke: `POST /jderest/v2/orchestrator/${ORCH_NAME}`,
          discover: "GET /jderest/v2/orchestrator",
        },
        history: summary,
      });
    }

    if (url.pathname === "/jderest/v2/orchestrator" && req.method === "GET") {
      return json({
        orchestrations: [
          {
            name: ORCH_NAME,
            description:
              "Return F986110/F986114-style batch job history for dashboard design.",
            inputs: [
              { name: "szUBE", type: "string", required: false },
              { name: "szStatus", type: "string", required: false },
              { name: "mnLimit", type: "number", required: false },
            ],
          },
        ],
      });
    }

    const orchMatch = url.pathname.match(
      /^\/jderest\/v2\/orchestrator\/([A-Za-z0-9_]+)$/,
    );
    if (orchMatch && (req.method === "POST" || req.method === "GET")) {
      return handleOrch(req, orchMatch[1]!);
    }

    if (
      url.pathname === `/orch/${ORCH_NAME}` &&
      (req.method === "POST" || req.method === "GET")
    ) {
      return handleOrch(req, ORCH_NAME);
    }

    return notFound(`No route for ${req.method} ${url.pathname}`);
  },
});

console.log(`Mock JDE Orchestrator listening on http://localhost:${server.port}`);
console.log(`  POST /jderest/v2/orchestrator/${ORCH_NAME}`);
console.log(`  GET  /health`);
