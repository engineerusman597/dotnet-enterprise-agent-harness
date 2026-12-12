#!/usr/bin/env bash
set -euo pipefail
cd /database
# Only this generated alphabet can be substituted into the T-SQL password literal.
if [[ ! ${HARNESS_PROBE_PASSWORD:-} =~ ^[a-zA-Z0-9_!-]{20,96}$ ]]; then
    echo "Use the generated local probe password format." >&2
    exit 1
fi
sqlcmd=(/opt/mssql-tools18/bin/sqlcmd -b -C -S "${SQL_HOST:-sql}")
"${sqlcmd[@]}" -U sa -i scripts/provision.sql
"${sqlcmd[@]}" -U sa -i scripts/probe.sql
if [[ ! ${HARNESS_CATALOG_PASSWORD:-} =~ ^[a-zA-Z0-9_!-]{20,96}$ ]]; then
    echo "Generate a catalog password with New-LocalEnvironment.ps1." >&2
    exit 1
fi
"${sqlcmd[@]}" -U sa -i scripts/catalog.sql
for secret in "${HARNESS_TENANT1_PASSWORD:-}" "${HARNESS_TENANT2_PASSWORD:-}"; do
    [[ $secret =~ ^[a-zA-Z0-9_!-]{20,96}$ ]] || { echo "Generate reporting credentials." >&2; exit 1; }
done
"${sqlcmd[@]}" -U sa -i scripts/reporting.sql
"${sqlcmd[@]}" -U sa -i scripts/security.sql
SQLCMDPASSWORD="$HARNESS_PROBE_PASSWORD" "${sqlcmd[@]}" -U harness_probe -d HarnessCommerce \
    -Q "SET NOCOUNT ON; IF NOT EXISTS (SELECT 1 FROM dbo.SampleVersion WHERE Version = 1) THROW 51110, 'Source unavailable.', 1;"
