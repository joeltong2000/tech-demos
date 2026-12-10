# Ops assistant memory

## Servers

- The JDE batch server hostname is jde-batch-01. (2025-11-01)
- Production SQL Server lives on sql-prod-01.corp.

## Tooling

- Don't use PowerShell 7 for the overnight JDE job wrappers — Windows PowerShell 5.1 is what ops standardized on. (2026-01-12)
- Run `Get-JdeJobStatus -Job R00PURGE` after every batch window.
- Run Get-JdeJobStatus -Job R00PURGE after each overnight batch.

## Network

- The AIS orchestrator lives north of the DMZ jump host. (2026-01-03)
- Staging JDE UBE logs land in \\files\jde\ube\staging.
