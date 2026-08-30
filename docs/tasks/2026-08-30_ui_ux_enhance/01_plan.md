# 📋 Kế hoạch Triển khai — Agent Omp (Vòng 1: Nâng cấp UI/UX nâng cao)

**Agent:** Omp (Oh My Posh — UI/UX & Client Agent)  
**Worktree:** `C:\Users\User\Documents\CODE\albionpulse-wt-omp`  
**Branch:** `feature/agent-omp`  
**Ngày:** 2026-08-30  
**Người điều phối & QC:** Leader (Claude Code)

---

## 1. Mục tiêu & Yêu cầu nhiệm vụ

Tiếp nhận và hoàn thiện toàn diện giao diện UI/UX của ứng dụng theo phong cách Modern Slate Theme, hướng tới trải nghiệm mượt mà, trực quan trên máy tính phổ thông:

1. **Kế thừa & Chốt chuẩn DataGrid UI (Trades, Mails, Flip, Gathering, Legendary, Loot, Logs):**
   - Đồng bộ hoàn toàn bảng màu Slate Theme: `Background="{DynamicResource AFMCardBackground}"`, `RowBackground="{DynamicResource AFMCardBackground}"`, `BorderBrush="{DynamicResource AFMCardBorder}"`, `BorderThickness="1"`.
   - Header column chuẩn hóa nền Slate tối (`#202024` / `#3F3F46` khi hover).
   - Ràng buộc chiều cao DataGrid trong Grid row `*` để kích hoạt cơ chế **UI Virtualization** gốc của Avalonia, giảm tải tối đa RAM/CPU khi hiển thị danh sách lớn.

2. **Dashboard — Trải nghiệm Nâng cao & Empty States:**
   - Hoàn thiện **Gaming Launcher Hero Card** với chỉ báo trạng thái 3 mức trực quan:
     - 🟢 **Đang chạy (Running):** Xanh lá `#10B981`, hiển thị vị trí/trạng thái kết nối.
     - 🟡 **Đang dò tìm (Searching):** Vàng cam `#F59E0B`, quét tiến trình và đếm ngược.
     - ⚪ **Chưa mở (Stopped):** Xám `#71717A`, nút bấm "Khởi chạy Albion Online" nổi bật.
   - Sửa lỗi layout Grid rows phân tách độc lập (Row 0 đến Row 7), loại bỏ xung đột xếp chồng card.
   - Thiết kế các màn hình chờ, trạng thái rỗng (Empty State overlays) cho Dashboard, Trades, Mails, FlipProfit với biểu tượng minh họa và hướng dẫn rõ ràng.

3. **Robustness UI & Chống chạy trùng an toàn:**
   - Xác nhận cơ chế **Named Mutex** (`new Mutex(true, "AlbionPulse", out bool isNew)`) thay thế phương thức duyệt danh sách và kết liễu tiến trình bằng `Process.Kill()`.
   - Lưu trữ `_mutex` trong `static` field để tránh GC thu hồi sớm.

4. **Localization Đầy đủ (i18n):**
   - Loại bỏ triệt để chuỗi hardcode tiếng Việt trong XAML.
   - Bổ sung đối xứng toàn bộ key vào `Strings.vi-VN.axaml` và `Strings.en-US.axaml`.

5. **Nâng cấp Dependency Bảo mật:**
   - Cập nhật an toàn `SQLitePCLRaw.lib.e_sqlite3` (2.1.13) và `Tmds.DBus.Protocol` (0.21.3) trong `AlbionDataAvalonia.csproj`.

---

## 2. Phân tích hiện trạng & Giải pháp

| Khu vực | Hiện trạng | Giải pháp triển khai |
|---|---|---|
| **Trades & Mails DataGrid** | Một số style còn viền xám mặc định, thiếu empty state khi chưa load | Áp dụng đầy đủ DynamicResource Slate Theme, bổ sung Empty State Overlay với icon và mô tả |
| **Dashboard Layout** | Grid Rows có phần chồng lấn row index (Row 3, 4) | Chuẩn hóa 8 hàng phân định rõ ràng (Row 0-7) không đè nhau |
| **Hero Card Launcher** | Thiếu phản hồi trạng thái dò tìm thời gian thực | Bổ sung `IsSearchingGame`, `GameStatusBrush`, `GameStatusSubText` và scan timer 3s |
| **Flip / Gathering / Legendary / Loot** | Màu sắc viền và nền bảng chưa đồng bộ Slate | Thống nhất `AFMCardBackground`, `AFMCardBorder`, column header hover color |
| **SettingsView** | Một số chuỗi Launcher còn hardcode tiếng Việt | Bổ sung `Launcher_SettingsSection`, `Launcher_GamePathWatermark` vào 2 file Localization |
| **App Process Check** | Code cũ dùng `Process.GetProcesses()` và rủi ro `Kill()` | Dùng `Named Mutex` đơn giản, chuẩn OS, tự giải phóng khi tắt |

---

## 3. Phạm vi tệp sở hữu & Cam kết ranh giới

Theo đúng quy tắc `RULES_OMP.md`:
- **Chỉ sửa:** `Views/`, `ViewModels/`, `App.axaml.cs` (UI/process check), `Localization/`, `AlbionDataAvalonia.csproj`.
- **Tuyệt đối không chạm:** `DB/`, `Combat/`, `Loot/` (service), `Gathering/` (service), `Legendary/` (service), `Network/`, `Auth/`, `Migrations/`, `docs/timeline.md`, `docs/handoff/**`.
