/** F986110 / F986114-style batch job history row (JDE data-dictionary names). */
export interface BatchJobRow {
  /** JCJOBNBR — server job number */
  mnJobNumber: number;
  /** JCUBE — UBE (report) name */
  szUBE: string;
  /** JCVERS — version */
  szVersion: string;
  /** JCUSER — submitting user */
  szUser: string;
  /** JCJOBQUE — job queue */
  szQueue: string;
  /** JCEXEHOST — execution server */
  szServer: string;
  /** JCSBMTIME — submit timestamp (ISO) */
  jdSubmit: string;
  /** JCSTRTIME — start timestamp (ISO), null if still waiting */
  jdStart: string | null;
  /** JCENDTIME — end timestamp (ISO), null if waiting/running */
  jdEnd: string | null;
  /** JCJOBSTS — D=Done, E=Error, W=Waiting */
  szStatus: "D" | "E" | "W";
  /** Derived runtime in seconds (0 if not finished) */
  mnRuntimeSeconds: number;
  /** Records processed (0 = zero-record / unused pattern) */
  mnRecords: number;
}

export interface AisOrchestrationResponse {
  jde__status: "SUCCESS" | "ERROR";
  jde__startTimestamp: string;
  jde__endTimestamp: string;
  jde__serverExecutionSeconds: number;
  jde__simpleMessage?: string;
  ORCH_BatchJobHistory?: {
    szEnvironment: string;
    mnRowCount: number;
    JobHistory: BatchJobRow[];
  };
  OrchestrationException?: {
    ExceptionId: string;
    Message: string;
  };
}

export type ChartType = "bar" | "line" | "table" | "hbar";

export interface DashboardKpi {
  id: string;
  label: string;
  value: string;
  unit?: string;
  tone: "ok" | "warn" | "bad" | "info";
  detail?: string;
}

export interface ChartSeriesPoint {
  label: string;
  value: number;
  secondary?: number;
  meta?: string;
}

export interface DashboardChart {
  id: string;
  type: ChartType;
  title: string;
  subtitle?: string;
  points: ChartSeriesPoint[];
  valueLabel?: string;
}

export interface DashboardSpec {
  title: string;
  subtitle: string;
  generatedAt: string;
  model: string;
  windowDays: number;
  kpis: DashboardKpi[];
  charts: DashboardChart[];
  wiringNote: string;
  insights: string[];
}

export interface DesignerOptions {
  /** Force mock planner even if API key is present. Default true for offline demos. */
  useMock?: boolean;
  windowDays?: number;
}
