#!/usr/bin/env bash
# Dùng: scripts/restore.sh prod <tên|latest> [--into <db>]
#   restore.sh prod latest                         → dump mới nhất vào DB tạm restore_check
#   restore.sh prod pre-<SHA> --into tedu_market   → ghi đè production: dừng api, web trước và gõ xác nhận
set -euo pipefail
trap 'echo "LỖI dòng $LINENO (exit $?): $BASH_COMMAND" >&2' ERR
cd "$(dirname "$0")/.."
ENV="${1:?env}"; NAME="${2:?tên dump hoặc latest}"; DB=restore_check
[ "$ENV" = prod ] || { echo "Chỉ có môi trường prod" >&2; exit 2; }
if [ "${3:-}" = --into ]; then DB="${4:?thiếu tên DB sau --into}"; fi
[[ "$DB" =~ ^[a-z_][a-z0-9_]*$ ]] || { echo "Tên DB không hợp lệ: $DB" >&2; exit 2; }
envget() { sed -n "s/^$1=//p" .env.prod | head -1 | sed 's/^"\(.*\)"$/\1/'; }   # như deploy.sh, không source
BACKUP_REMOTE=$(envget BACKUP_REMOTE)
export IMAGE_TAG=$(cat .tag-prod)
compose=(docker compose -p tedu-prod -f docker-compose.prod.yml --env-file .env.prod)
psql=("${compose[@]}" exec -T postgres psql -U tedu -v ON_ERROR_STOP=1 -At)
mkdir -p backups

# 1. Chọn dump: trên VPS trước, không có thì tải từ S3
if [ "$NAME" = latest ]; then
  FILE=$(ls -1t backups/*.dump 2>/dev/null | head -1 || true)
  if [ -z "$FILE" ] && [ -n "$BACKUP_REMOTE" ]; then
    KEY=$(aws s3 ls "${BACKUP_REMOTE}/db/" | sort | tail -1 | awk '{print $4}')
    if [ -n "$KEY" ]; then FILE="backups/$KEY"; aws s3 cp "${BACKUP_REMOTE}/db/$KEY" "$FILE"; fi
  fi
else
  FILE="backups/${NAME%.dump}.dump"
  if [ ! -f "$FILE" ] && [ -n "$BACKUP_REMOTE" ]; then
    aws s3 cp "${BACKUP_REMOTE}/db/$(basename "$FILE")" "$FILE"
  fi
fi
[ -n "${FILE:-}" ] && [ -f "$FILE" ] || { echo "Không tìm thấy dump: $NAME" >&2; exit 1; }
echo "==> $FILE → DB $DB"

# 2. Ghi đè production: chỉ khi không còn kết nối và người chạy gõ đúng tên DB
if [ "$DB" = tedu_market ]; then
  conns=$("${psql[@]}" -d postgres -c "SELECT count(*) FROM pg_stat_activity WHERE datname='tedu_market'")
  [ "$conns" = 0 ] || { echo "Còn $conns kết nối vào tedu_market: dừng api, web trước" >&2; exit 1; }
  read -r -p "GHI ĐÈ tedu_market bằng $FILE. Gõ tedu_market để tiếp tục: " ok
  [ "$ok" = tedu_market ] || { echo "Đã hủy" >&2; exit 1; }
fi

# 3. Tạo lại DB đích rồi restore trong một transaction: lỗi giữa chừng thì không để lại DB dở
"${psql[@]}" -d postgres -c "DROP DATABASE IF EXISTS ${DB}" -c "CREATE DATABASE ${DB}"
"${compose[@]}" exec -T postgres pg_restore -U tedu -d "$DB" --no-owner --single-transaction < "$FILE"
n=$("${psql[@]}" -d "$DB" -c "SELECT count(*) FROM information_schema.tables WHERE table_schema NOT IN ('pg_catalog','information_schema')")
echo "OK $FILE → $DB ($n bảng)"
