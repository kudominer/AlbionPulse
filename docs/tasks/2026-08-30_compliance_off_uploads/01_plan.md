# 📋 Kế hoạch Triển khai — Agent Omp (Vòng 2: Compliance — Xóa hoàn toàn mục Uploads khỏi Giao diện)

**Agent:** Omp (Oh My Posh — UI/UX & Client Agent)  
**Worktree:** `C:\Users\User\Documents\CODE\albionpulse-wt-omp`  
**Branch:** `feature/agent-omp`  
**Ngày:** 2026-08-30  
**Người điều phối & QC:** Leader (Claude Code)

---

## 1. Bối cảnh & Mục tiêu Compliance (Rào chắn Tuân thủ)

Chủ dự án đã quyết định **tắt hoàn toàn chức năng gửi dữ liệu lên máy chủ (Upload)** và **chỉ giữ nguyên chức năng tải về / phân tích tại local**.  
Mục tiêu cốt lõi của Vòng 2 đối với Agent Omp (UI/UX) là **xóa sạch toàn bộ các thành phần giao diện liên quan đến Uploads / Gửi dữ liệu** trong màn hình Cài đặt (`SettingsView.axaml`):
1. Loại bỏ triệt để mọi dấu vết khiến nhà phát hành Albion Online (SBI) hoặc người dùng nghi ngờ ứng dụng có hành vi gửi dữ liệu trái phép.
2. Xóa toàn bộ `TabItem Header="Uploads"` (chứa cấu hình số luồng song song `DesiredThreadCount`, slider điều khiển, và bảng hiệu năng giải PoW `PowSolveStatistics`).
3. Xóa toàn bộ `TabItem Header="Sharing"` (chứa chức năng chia sẻ đơn hàng private upload giữa các tài khoản).
4. Dọn dẹp an toàn các event handlers mồ côi trong code-behind `SettingsView.axaml.cs` và hủy đăng ký timer/event thừa trong `SettingsViewModel.cs`.
5. Đảm bảo build **0 Error**, giữ nguyên toàn bộ các tab Cài đặt khác (General, Combat, Gathering, Loot, Awakened, Backup).

---

## 2. Phân tích hiện trạng & Giải pháp

| Khu vực | Hiện trạng | Giải pháp xử lý |
|---|---|---|
| **Tab "Uploads"** (`SettingsView.axaml`) | Hiển thị "Parallel uploads", slider `DesiredThreadCount`, và bảng thống kê "Pow solve performance" | Xóa hoàn toàn `<TabItem Header="Uploads"> ... </TabItem>` |
| **Tab "Sharing"** (`SettingsView.axaml`) | Hiển thị mô tả "Add the people you want to share private uploads with..." và danh sách bạn bè chia sẻ upload | Xóa hoàn toàn `<TabItem Header="Sharing"> ... </TabItem>` |
| **Code-behind** (`SettingsView.axaml.cs`) | Chứa 2 event handler `CopyUserIdButton_Click` và `RemoveSharedUserButton_Click` của tab Sharing | Xóa 2 event handler mồ côi, giữ lại cấu trúc chuẩn |
| **ViewModel** (`SettingsViewModel.cs`) | Đăng ký timer và event `_playerState.OnPlayerStateChanged += ... MaybeUpdatePowSolveStatistics` | Hủy đăng ký event thừa, giữ nguyên các properties/commands để không làm hỏng interface |
| **Ranh giới tệp tin** (`UserSettings.cs`) | Chứa các thuộc tính `DesiredThreadCount`, `UploadSpecsToAfm`, v.v. | **Không sửa** (tệp do Agy sở hữu) — ghi rõ bàn giao cho Agy trong báo cáo walkthrough |

---

## 3. Phạm vi tệp tác động

- `AlbionDataAvalonia/Views/SettingsView.axaml` (Xóa tab Uploads & Sharing)
- `AlbionDataAvalonia/Views/SettingsView.axaml.cs` (Dọn event handlers mồ côi)
- `AlbionDataAvalonia/ViewModels/SettingsViewModel.cs` (Dọn event subscription)
- `docs/tasks/2026-08-30_compliance_off_uploads/` (`01_plan.md`, `03_walkthrough.md`)
