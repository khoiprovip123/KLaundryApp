#!/usr/bin/env bash
# Postgres dev standalone (individual container, không dùng docker-compose).
# postgres / 123123, localhost:5432 — khớp appsettings.Development.json.
set -euo pipefail
cd "$(dirname "$0")"

docker rm -f laundry-postgres-dev 2>/dev/null || true

docker run -d \
  --name laundry-postgres-dev \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=123123 \
  -e POSTGRES_DB=LaundryDB \
  -p 5432:5432 \
  -v laundry-postgres-dev-data:/var/lib/postgresql/data \
  -v "$PWD/docker/postgres/init:/docker-entrypoint-initdb.d:ro" \
  --restart unless-stopped \
  postgres:15-alpine

# ponytail: init scripts chỉ chạy khi volume mới; muốn reset DB thì xoá volume
# laundry-postgres-dev-data rồi chạy lại script.
until docker exec laundry-postgres-dev pg_isready -U postgres -d LaundryDB >/dev/null 2>&1; do
  sleep 1
done
echo "ready: postgresql://postgres:123123@localhost:5432/LaundryDB (+ LaundrySharedDB)"
