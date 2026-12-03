---
date: 2026-12-03
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-38, FR-39, 2026-11-11-chia-doanh-thu-theo-ty-le-instructor.md, 2026-11-11-ty-le-chia-sao-chep-vao-order-khi-hoan-thanh.md]
cards: [T59]
---
# Tỷ lệ chia là số nguyên phần trăm, Tỷ lệ chia chung mặc định 70

## Bối cảnh
T59 cần kiểu dữ liệu cho Tỷ lệ chia riêng/chung và giá trị Tỷ lệ chia chung mặc định. PRD Q-24 chưa chốt giá trị tỷ lệ chung.

## Các lựa chọn đã xem xét
- Phân số `decimal` 0-1: không chọn, dễ nhầm đơn vị với `DiscountPercent` đang là số nguyên %.
- Số nguyên phần trăm 0-100 (giống `DiscountPercent`): được chọn.
- Mặc định 0% (nền tảng giữ hết): không chọn, Instructor không nhận gì khi chưa cấu hình.
- Mặc định 70%: được chọn tạm.

## Quyết định
`InstructorShareRate` (cột `share_rate`, `int` null, check 0-100) và `DefaultShareRate` (cấu hình `Revenue:DefaultShareRate`, mặc định 70) là số nguyên phần trăm. Hồ sơ Instructor trả cả hai để App quản trị hiện tỷ lệ đang dùng. Đặt/xóa qua `PUT`/`DELETE /api/v1/instructor-profiles/{id}/share-rate` (Admin).

## Lý do
Cùng đơn vị với Phần trăm giảm; giá trị 70 chỉ là mặc định có thể đổi bằng cấu hình mà không sửa code. Chủ dự án cần xác nhận con số.

## Đánh đổi / hệ quả
Không biểu diễn được tỷ lệ lẻ (vd 62,5%). T60 làm tròn tiền khi nhân tỷ lệ.
