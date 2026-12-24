# JDE E1 Log Triage Agent

A C# (.NET 9) demo of a multi-step agent that reads **JD Edwards EnterpriseOne Tools 9.2.9** logs from a Windows / WebLogic HTML Server estate and writes a correlated CNC triage report.

The bundled logs are **100% synthetic** (`E1ENT01.demo.local`, `E1JAS01.demo.local`, `PD920_DEMO`, users `JSMITH` / `MJONES` / `AKHAN`). The happy path needs **no API keys**.

## Run it

Requires the [.NET 9 SDK](https://dotnet.microsoft.com/download).

```bash
cd apps/jde-e1-log-triage-agent
dotnet run --project src/JdeE1LogTriage -- --logs sample-logs --out out
```

The agent:

1. Discovers `jde_*.log`, `jdedebug_*.log`, `e1root_*.log`, and WebLogic `JAS_MS1.log` / `AdminServer.log`
2. Parses timestamps, PID/TID, user, BSFN, and error codes (`JDB9900401`, `COB0000001`, `COSE#1000`, `BEA-000337`, …)
3. Correlates three multi-file incident chains
4. Diagnoses with an offline 9.2.9 + WebLogic runbook (or a live tool-calling LLM if `OPENAI_API_KEY` is set)
5. Prints a terminal report and writes `out/triage-report.html` plus `out/triage-report.json`

Open `out/triage-report.html` in a browser. All report text is selectable.

## Optional live LLM mode

```bash
cp .env.example .env
# set OPENAI_API_KEY, and optionally OPENAI_BASE_URL / OPENAI_CHAT_MODEL_ID
dotnet run --project src/JdeE1LogTriage -- --logs sample-logs --out out
```

If the key is missing or the model call fails, the agent falls back to offline mode.

## Tests

```bash
dotnet test
```

## Sample incidents

| Incident | What the logs show |
| --- | --- |
| Sales order deadlock | `ORA-00060` / `JDB9900401` on F4211 in `jde_10482.log`, JAS `COSE#1000` for `F4211FSEndDoc`, WebLogic `BEA-000337` stuck thread |
| CallObject zombie | `COB0000001` kernel crash in `jde_10501.log`, JAS `COSE#1017`, expired `E1UserSession` |
| UBE + JDBj pool | `R42565` timeout in `jde_22018.log`, `JDBMaxPoolSizeException` in `e1root_0.log`, AdminServer pool health |

This app uses the .NET SDK (`dotnet`), not Bun. Bun remains the monorepo standard for JavaScript/TypeScript demos.
