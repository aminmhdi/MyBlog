#!/usr/bin/env bash
# Backs up the database and uploaded images into ./backups and keeps 14 days.
# Run from the project folder, e.g. daily from cron:  0 3 * * * cd /opt/myblog && ./scripts/backup.sh
set -euo pipefail
cd "$(dirname "$0")/.."
COMPOSE="docker compose -f docker-compose.yml"
STAMP=$(date +%F)
mkdir -p backups

$COMPOSE exec -T sqlserver sh -c \
  "/opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -Q \"BACKUP DATABASE MyBlog TO DISK='/var/opt/mssql/MyBlog-$STAMP.bak' WITH INIT\""
$COMPOSE cp "sqlserver:/var/opt/mssql/MyBlog-$STAMP.bak" "backups/MyBlog-$STAMP.bak"
$COMPOSE exec -T sqlserver rm -f "/var/opt/mssql/MyBlog-$STAMP.bak"

$COMPOSE exec -T web tar czf - -C /app/uploads . > "backups/uploads-$STAMP.tgz"

find backups -type f \( -name 'MyBlog-*.bak' -o -name 'uploads-*.tgz' \) -mtime +14 -delete
echo "Backup written to backups/MyBlog-$STAMP.bak and backups/uploads-$STAMP.tgz"
