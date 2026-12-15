#!/usr/bin/env bash
# Smoke test 11–15 của docs/deploy.md mục 6. Dùng: scripts/smoke.sh tedutech.vn
set -uo pipefail
D=${1:?Thiếu domain gốc, ví dụ tedutech.vn}
fail=0
check() {                       # check "<mô tả>" <mã mong đợi> <lệnh curl trả mã>
  local name=$1 want=$2; shift 2
  local got; got=$("$@") || true
  if [[ "$got" == "$want" ]]; then echo "PASS $name"; else echo "FAIL $name (nhận $got, cần $want)"; fail=1; fi
}
code() { curl -s -o /dev/null -w '%{http_code}' "$@"; }

check "11 api /health/ready"        200 code "https://api.$D/health/ready"
check "12 danh sách khóa học"       200 code "https://api.$D/api/v1/courses?page=1"
t=$(curl -s -o /dev/null -w '%{time_total}' "https://api.$D/api/v1/courses?page=1")
awk -v t="$t" 'BEGIN{exit !(t<0.3)}' && echo "PASS 12 thời gian ${t}s" || { echo "FAIL 12 thời gian ${t}s >= 0.3s"; fail=1; }
check "13 web /courses"             200 code "https://$D/courses"
check "13 admin"                    200 code "https://admin.$D/"
check "13 http -> https"            301 code "http://$D/"
check "14 hook sai token"           400 code -X POST "https://api.$D/api/v1/payments/hook" -H 'X-API-Token: sai'
curl -s -X POST "https://api.$D/api/v1/payments/hook" -H 'X-API-Token: sai' | grep -q INVALID_TOKEN \
  && echo "PASS 14 mã INVALID_TOKEN" || { echo "FAIL 14 thiếu INVALID_TOKEN"; fail=1; }
check "15 manifest token sai"       403 code "https://api.$D/api/v1/video-playback/sai/playlist.m3u8"
check "15 đường dẫn nội bộ"         404 code "https://api.$D/protected-video/hls/x/playlist.m3u8"
exit $fail
