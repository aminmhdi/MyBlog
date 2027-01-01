#!/usr/bin/env bash
# Runs in the `backup` container. Saves the database and uploads into ./backups and keeps 14 days.
# By hand: docker compose -f docker-compose.yml exec backup bash /scripts/backup.sh
set -euo pipefail
STAMP=$(date +%F)

# SQL Server writes this file into its own volume; FORMAT overwrites yesterday's.
/opt/mssql-tools18/bin/sqlcmd -C -b -S sqlserver -U sa -P "$DB_PASSWORD" \
  -Q "BACKUP DATABASE MyBlog TO DISK='/var/opt/mssql/backup.bak' WITH FORMAT"
# cat, not cp: cp would keep permissions that stop the host user from reading it.
cat /var/opt/mssql/backup.bak > "/backups/MyBlog-$STAMP.bak"

tar czf "/backups/uploads-$STAMP.tgz" -C /uploads .

find /backups -type f \( -name 'MyBlog-*.bak' -o -name 'uploads-*.tgz' \) -mtime +14 -delete
echo "Backup written: MyBlog-$STAMP.bak, uploads-$STAMP.tgz"
