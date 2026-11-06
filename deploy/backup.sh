#!/usr/bin/env bash
# Backs up the EFG Events database to backups/EMS-<date and time>.bak, next to docker-compose.yml:
#
#   sudo ./deploy/backup.sh
#
# Any SQL Server can restore the file with RESTORE DATABASE.
set -euo pipefail
cd "$(dirname "$0")/.."

name="EMS-$(date +%Y%m%d-%H%M%S).bak"
inside="/var/opt/mssql/data/${name}"

docker compose exec -T db sh -c "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -b \
  -Q \"BACKUP DATABASE EMS TO DISK = N'${inside}' WITH INIT\"" >/dev/null
mkdir -p backups
docker compose cp "db:${inside}" "backups/${name}" >/dev/null 2>&1
docker compose exec -T db rm "${inside}"
echo "Saved backups/${name}"
