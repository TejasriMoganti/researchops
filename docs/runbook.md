# Upgrade runbook
- Confirm database health and tenant version; record proposal count.
- Choose target tenant; ensure failure injection is disabled for normal upgrade.
- Execute upgrade; verify version and proposal count; inspect correlated logs.
- On injected failure, verify transaction rollback and unchanged version; clear injection and retry.
- For logical rollback, select rollback and verify version 1.
- Capture screenshots and smoke test output as evidence.

## Optional Windows/IIS extension (not implemented)
On a Windows x64 test VM install IIS, the matching .NET Hosting Bundle, and SQL Server. Publish with `dotnet publish -c Release -o publish`. Configure an IIS site pointing to publish, an application pool with No Managed Code, and a test-only connection string with database creation permissions. Restrict network access. Verify /api/health and the smoke tests (adjust URL). Add actual IIS W3C log parsing and Windows Event Log collection before claiming these capabilities. Use synthetic SMTP messages or a local test mail server. Document evidence and limitations.
