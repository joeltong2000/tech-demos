import type { AisOrchestrationResponse, BatchJobRow } from "../types";

export const ORCH_NAME = "ORCH_BatchJobHistory";

export function buildAisResponse(
  rows: BatchJobRow[],
  filters?: { ube?: string; status?: string; limit?: number },
): AisOrchestrationResponse {
  const start = new Date();
  let filtered = rows;
  if (filters?.ube) {
    const ube = filters.ube.toUpperCase();
    filtered = filtered.filter((r) => r.szUBE.toUpperCase() === ube);
  }
  if (filters?.status) {
    const st = filters.status.toUpperCase();
    filtered = filtered.filter((r) => r.szStatus === st);
  }
  const limit = filters?.limit && filters.limit > 0 ? filters.limit : filtered.length;
  const slice = filtered.slice(0, limit);
  const end = new Date();

  return {
    jde__status: "SUCCESS",
    jde__startTimestamp: start.toISOString(),
    jde__endTimestamp: end.toISOString(),
    jde__serverExecutionSeconds:
      Math.round(((end.getTime() - start.getTime()) / 1000) * 1000) / 1000,
    ORCH_BatchJobHistory: {
      szEnvironment: "DEMO",
      mnRowCount: slice.length,
      JobHistory: slice,
    },
  };
}
