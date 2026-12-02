# ResearchOps
Independent local portfolio prototype for higher education SaaS upgrade support. Three fictional university tenants, synthetic proposal data, SQL-backed version transitions, transactional failure recovery, and polling-based diagnostic dashboard.

## Quick start
Install Docker Desktop, Git, and Python 3. On Apple Silicon SQL Server uses amd64 emulation, which may fail; use an x86-64 Windows/Linux machine if needed.

```sh
cp .env.example .env
# Edit .env and choose a strong local password (letters, numbers, !).
docker compose up -d --build
docker compose logs -f app
```
Open http://localhost:8080. Press Ctrl+C to exit log viewing, not the app. Run `python3 scripts/smoke.py` from the repository root. `docker compose down` stops services; `docker compose down -v` deletes all demo data.

## Demonstration
1. Upgrade north from version 1 to 2; verify proposal count stays constant.
2. Roll back north to 1.
3. Select SMTP failure and upgrade; verify version stays 1 and logs share a correlation ID.
4. Repeat for database and configuration failures.
5. Verify west and central are unchanged.

## Scope and limitations
Version transitions are logical tenant version changes, not actual binary deployments or schema migrations. Rollback changes the version marker; injected failures roll back SQL transactions. IIS and SMTP errors are synthetic; no live IIS, SMTP or Windows Event Log collection. Diagnostics are in-memory and reset on restart. No authentication or production security; bind locally only. SQL uses a privileged demo account and a dedicated database; never reuse real credentials or data. No affiliation with Huron. CI is configured but must be run to verify build and tests.

## Publish
Create an empty repository on GitHub, then run:
```sh
git init -b main
git add .
git commit -m "Build ResearchOps upgrade simulation"
git remote add origin https://github.com/YOUR-USERNAME/researchops-saas-upgrade-platform.git
git push -u origin main
```
Check the Actions tab. Do not claim a passing build until it passes.

## Application Screenshots

### 1. ResearchOps Dashboard

Overview of three simulated university client environments with application version tracking, upgrade controls, rollback controls, and live diagnostics.

![ResearchOps Dashboard](docs/screenshots/01-dashboard.png)

### 2. Successful Application Upgrade

Successful upgrade from Version 1 to Version 2 with proposal count validation and diagnostic logging.

![Successful Upgrade](docs/screenshots/02-successful-upgrade.png)

### 3. Failure Simulation and Diagnostics

Simulated SQL database failure demonstrating error detection, transaction rollback, and correlation ID-based troubleshooting.

![Failure Diagnostics](docs/screenshots/03-failure-diagnostics.png)

### 4. Successful Application Rollback

Restoration of the previous application version while preserving existing research proposal counts.

![Successful Rollback](docs/screenshots/04-successful-rollback.png)

### 5. Automated CI Testing

GitHub Actions workflow demonstrating automated application builds, smoke testing, diagnostic log collection, and container cleanup.

![CI Pipeline](docs/screenshots/05-ci-pipeline.png)

