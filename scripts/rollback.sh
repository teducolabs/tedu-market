#!/usr/bin/env bash
# Quay production về image trước: ./scripts/rollback.sh   (không tham số)
set -euo pipefail
cd "$(dirname "$0")/.."
envget() { sed -n "s/^$1=//p" .env.prod | head -1 | sed 's/^"\(.*\)"$/\1/'; }   # như deploy.sh, không source
SMOKE_DOMAIN=$(envget SMOKE_DOMAIN); : "${SMOKE_DOMAIN:?Thiếu SMOKE_DOMAIN trong .env.prod}"
compose=(docker compose -p tedu-prod -f docker-compose.prod.yml --env-file .env.prod)

CUR=$(cat .tag-prod); PREV=$(cat .tag-prod.prev)
[ "$CUR" != "$PREV" ] || { echo "Không có bản trước khác bản hiện tại" >&2; exit 1; }
echo "==> $(date +%H:%M:%S) Rollback $CUR -> $PREV"

export IMAGE_TAG="$PREV"
"${compose[@]}" up -d --remove-orphans --wait --wait-timeout 120
./scripts/smoke.sh "$SMOKE_DOMAIN"

echo "$PREV" > .tag-prod
echo "$CUR" > .tag-prod.bad
echo "==> $(date +%H:%M:%S) Production chạy $PREV. Bản lỗi ghi ở .tag-prod.bad"

cat <<EOF
Schema (người quyết định, script KHÔNG tự chạy):
  - Migration của $CUR theo expand/contract: không làm gì thêm.
  - Có Down: dùng migrator của BẢN LỖI để lùi về migration cuối của bản $PREV:
      IMAGE_TAG=$CUR ${compose[*]} run --rm migrator <TênMigrationCuốiCủaBảnTrước>
  - Không có Down: restore dump, MẤT dữ liệu ghi sau dump, cần xác nhận:
      export IMAGE_TAG=$PREV
      ${compose[*]} stop api web && ./scripts/restore.sh prod pre-$CUR --into tedu_market && ${compose[*]} start api web
EOF
