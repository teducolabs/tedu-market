# Dùng: scripts/restore.sh prod <tên|latest> [--into <db>]
# Đầu script giống backup.sh: envget, export IMAGE_TAG=$(cat .tag-prod), mảng compose
# Mặc định restore vào DB tạm restore_check; chỉ restore đè tedu_market khi có --into tedu_market VÀ gõ xác nhận.
"${compose[@]}" exec -T postgres psql -U tedu -d postgres -c "DROP DATABASE IF EXISTS ${DB}" -c "CREATE DATABASE ${DB}"
"${compose[@]}" exec -T postgres pg_restore -U tedu -d "$DB" --no-owner < "$FILE"
