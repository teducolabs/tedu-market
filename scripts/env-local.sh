# Nạp .env.local vào shell hiện tại cho máy dev. Dùng: . scripts/env-local.sh (từ thư mục gốc repo).
# - Biến để trống coi như chưa đặt, không đè mặc định dev trong appsettings.Development.json (vd Cors__AllowedOrigins).
# - API dùng chung khóa root MinIO khi không đặt riêng (.env.example khối 4).
# shellcheck shell=bash

set -a
# shellcheck disable=SC1091
. ./.env.local
set +a

while IFS= read -r name; do
  if [ -z "${!name}" ]; then unset "$name" 2>/dev/null || true; fi
done < <(compgen -e)

export Minio__AccessKey="${Minio__AccessKey:-${MINIO_ACCESS_KEY:-}}"
export Minio__SecretKey="${Minio__SecretKey:-${MINIO_SECRET_KEY:-}}"
