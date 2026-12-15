#!/usr/bin/env bash
# Dùng: scripts/backup.sh <env> <tên>   vd: backup.sh prod daily | backup.sh prod pre-<SHA>
set -euo pipefail
cd "$(dirname "$0")/.."
ENV="${1:?env}"; NAME="${2:?tên}"
[ "$ENV" = prod ] || { echo "Chỉ có môi trường prod" >&2; exit 2; }
envget() { sed -n "s/^$1=//p" .env.prod | head -1 | sed 's/^"\(.*\)"$/\1/'; }   # như deploy.sh, không source
BACKUP_REMOTE=$(envget BACKUP_REMOTE); BACKUP_KEEP=$(envget BACKUP_KEEP)
export IMAGE_TAG=$(cat .tag-prod)     # compose cần biến này cho mọi lệnh, kể cả exec postgres
compose=(docker compose -p tedu-prod -f docker-compose.prod.yml --env-file .env.prod)
STAMP=$(date -u +%Y%m%dT%H%M%SZ)
[ "$NAME" = daily ] && FILE="backups/daily-${STAMP}.dump" || FILE="backups/${NAME}.dump"
mkdir -p backups

"${compose[@]}" exec -T postgres pg_dump -U tedu -d tedu_market -Fc > "$FILE"
n=$("${compose[@]}" exec -T postgres pg_restore --list < "$FILE" | grep -c "TABLE DATA" || true)
(( n > 0 )) || { echo "Dump hỏng: $FILE" >&2; exit 1; }
echo "OK $FILE ($n bảng có dữ liệu)"

# Giữ BACKUP_KEEP bản daily mới nhất trên VPS
ls -1t backups/daily-*.dump 2>/dev/null | tail -n +$(( ${BACKUP_KEEP:-7} + 1 )) | xargs -r rm --

if [ -n "${BACKUP_REMOTE:-}" ]; then
  aws s3 cp "$FILE" "${BACKUP_REMOTE}/db/$(basename "$FILE")"
  if [ "$NAME" = daily ]; then
    aws s3 sync video-data "${BACKUP_REMOTE}/video-data" --only-show-errors
    docker run --rm -v tedu-prod_minio-data:/data:ro -v "$PWD/backups:/out" busybox \
      tar czf "/out/minio-${STAMP}.tar.gz" -C /data .
    aws s3 cp "backups/minio-${STAMP}.tar.gz" "${BACKUP_REMOTE}/minio/" && rm "backups/minio-${STAMP}.tar.gz"
  fi
fi
