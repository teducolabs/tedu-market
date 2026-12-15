#!/usr/bin/env bash
# Deploy production: ./scripts/deploy.sh <SHA>. Chạy trên VPS tại /srv/tedu-market, user deploy.
set -euo pipefail
cd "$(dirname "$0")/.."

SHA="${1:?Dùng: scripts/deploy.sh <SHA>}"
[[ "$SHA" =~ ^[0-9a-f]{40}$ ]] || { echo "SHA phải là 40 ký tự hex" >&2; exit 2; }

# Đọc từng biến, KHÔNG `source .env.prod` (bash hiểu sai giá trị có dấu cách, `;`, `<`)
envget() { sed -n "s/^$1=//p" .env.prod | head -1 | sed 's/^"\(.*\)"$/\1/'; }   # không có biến: chuỗi rỗng
IMAGE_OWNER=$(envget IMAGE_OWNER);   : "${IMAGE_OWNER:?Thiếu IMAGE_OWNER trong .env.prod}"
SMOKE_DOMAIN=$(envget SMOKE_DOMAIN); : "${SMOKE_DOMAIN:?Thiếu SMOKE_DOMAIN trong .env.prod, vd tedutech.vn}"
compose=(docker compose -p tedu-prod -f docker-compose.prod.yml --env-file .env.prod)
log() { echo "==> $(date +%H:%M:%S) $*"; }

CUR=$(cat .tag-prod 2>/dev/null || true)
# Compose đọc ${IMAGE_TAG:?} cho cả file trước mọi lệnh: các bước trước migration dùng tag đang chạy
export IMAGE_TAG="${CUR:-$SHA}"

log "Pre-check: image có trên GHCR"
for img in api migrator web admin; do
  docker manifest inspect "ghcr.io/${IMAGE_OWNER}/tedu-market-${img}:${SHA}" >/dev/null
done

log "Pre-check: ổ đĩa trống >= 20%"
used=$(df --output=pcent /srv | tail -1 | tr -dc '0-9')
(( used <= 80 )) || { echo "Đĩa đã dùng ${used}%" >&2; exit 1; }

log "Lưu tag đang chạy"
if [ -n "$CUR" ] && [ "$CUR" != "$SHA" ]; then cp .tag-prod .tag-prod.prev; fi   # deploy lại cùng SHA: giữ .prev

log "Dump trước migration"
mkdir -p backups
"${compose[@]}" exec -T postgres pg_dump -U tedu -d tedu_market -Fc > "backups/pre-${SHA}.dump"
pg_list=$("${compose[@]}" exec -T postgres pg_restore --list < "backups/pre-${SHA}.dump" | wc -l)
(( pg_list > 0 )) || { echo "Dump rỗng hoặc hỏng" >&2; exit 1; }

export IMAGE_TAG="$SHA"
log "Migration (bundle trong image migrator)"
"${compose[@]}" run --rm migrator

log "Pull và chạy image mới"
"${compose[@]}" pull api web admin          # chỉ image của app; postgres, minio, seq đã ghim, đổi có chủ đích
"${compose[@]}" up -d --remove-orphans --wait --wait-timeout 120

log "Smoke test"
./scripts/smoke.sh "$SMOKE_DOMAIN"

echo "$SHA" > .tag-prod
docker image prune -f >/dev/null
log "Xong: production chạy $SHA"
