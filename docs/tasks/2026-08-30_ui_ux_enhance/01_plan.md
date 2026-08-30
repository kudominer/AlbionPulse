# Kế hoạch Triển khai: Nâng cấp UI/UX nâng cao (Vòng 1 - Agent Omp)

**Ngày:** 2026-08-30  
**Agent:** Omp (Oh My Posh) — UI/UX & Client  
**Branch:** `feature/agent-omp`  
**Mục tiêu:** Hoàn thiện và đồng bộ hóa toàn diện giao diện người dùng theo chuẩn Slate Theme, tối ưu hiệu năng máy phổ thông, nâng cao trải nghiệm Dashboard & Gaming Launcher Hero Card, bổ sung Empty States cho các tab và đảm bảo tính Robustness của ứng dụng.

---

## 1. Hiện trạng & Vấn đề phát hiện
1. **Trades & Mails DataGrid:** Đang sử dụng BorderBrush="Gray" và BorderThickness="0", chưa đồng bộ với bảng màu Slate (`AFMCardBackground`, `AFMCardBorder`), thiếu hiển thị trạng thái rỗng (empty state) khi chưa có dữ liệu.
2. **Các tab danh sách lớn khác (Gathering, Legendary, FlipProfit, Loot, Logs):**
   - DataGrid chưa đồng bộ Slate Theme (nền trắng/đen mặc định, viền mỏng hoặc không viền, header có độ tương phản chưa tối ưu).
   - `FlipProfitView.axaml` có nhiều chuỗi tiếng Việt bị hardcode trực tiếp trong XAML thay vì dùng Resource Dictionary.
   - Khi chưa có dữ liệu giao dịch (Closed Flips) hoặc tồn kho (Open Flips), giao diện hiển thị bảng trống trơn.
3. **Gaming Launcher Hero Card trên Dashboard:**
   - Trạng thái chỉ có 2 mức cơ bản (đang chạy / chưa mở) với màu xám chưa nổi bật, thiếu trạng thái "Đang dò tìm" (Searching/Scanning).
   - Nút "Tạo Shortcut" bị hardcode text tiếng Việt "🖥️ Tạo Shortcut" trong XAML.
   - Màn hình chờ game (`ShowGetInGame`) còn đơn điệu, cần nâng cấp thành Card Slate trực quan với icon và hướng dẫn rõ ràng.
4. **Robustness UI & Named Mutex:**
   - `CheckAppAlreadyRunning()` trong `App.axaml.cs` đang dùng `Process.Kill()` và duyệt toàn bộ process list của hệ điều hành, tiềm ẩn rủi ro xung đột hoặc treo trên máy yếu. Cần thay bằng `Named Mutex` (`new Mutex(true, "AlbionPulse", out bool isNew)`).
   - Cần bổ sung các dependency an toàn `SQLitePCLRaw.lib.e_sqlite3` và `Tmds.DBus.Protocol` vào `.csproj`.
5. **Localization:**
   - Cần bổ sung đầy đủ các chuỗi mới cho cả 2 ngôn ngữ `Strings.vi-VN.axaml` và `Strings.en-US.axaml`.

---

## 2. Giải pháp & Chi tiết thay đổi

### A. Kế thừa & Chốt Slate Theme cho DataGrids + Virtualization
- **TradesView.axaml & MailsView.axaml:**
  - Thiết lập `BorderThickness="1"`, `BorderBrush="{DynamicResource AFMCardBorder}"`, `Background="{DynamicResource AFMCardBackground}"`, `RowBackground="{DynamicResource AFMCardBackground}"`.
  - Giữ nguyên cấu trúc Virtualization với `Grid` Row `*`.
  - Thêm visual indicator / empty state khi danh sách rỗng.
- **GatheringView.axaml, LegendaryView.axaml, FlipProfitView.axaml, LootView.axaml, LogsView.axaml:**
  - Đồng bộ DataGrid với `AFMCardBackground`, `AFMCardBorder`, `RowBackground="{DynamicResource AFMCardBackground}"`.
  - Đồng bộ các StatCard, DetailSection theo token Slate.

### B. Dashboard & Gaming Launcher Hero Card
- Tinh chỉnh Hero Card thành Slate Card bo góc 10px, viền `AFMCardBorder` tinh tế, đèn trạng thái 3 cấp độ:
  1. 🟢 **Đang hoạt động (Running):** Xanh lá ngọc `#10B981` (`AFMProfitGreen`).
  2. 🟡 **Đang dò tìm (Searching):** Vàng hổ phách `#F59E0B` (`AFMAccentGold`).
  3. ⚫ **Chưa mở (Stopped):** Xám Slate `#71717A` (`AFMTextSecondary`).
- Tích hợp trạng thái Searching khi người dùng nhấn "Chơi Game" hoặc khi hệ thống đang quét tiến trình/gói tin.
- Chuẩn hóa nút bấm dùng Localization key (`Launcher_PlayGame`, `Launcher_CreateShortcut`).
- Nâng cấp màn hình chờ `ShowGetInGame` và `ShowChangeCity` theo chuẩn Slate Theme với icon minh họa và card hướng dẫn khắc phục sự cố.

### C. Robustness & Named Mutex
- Sửa `App.axaml.cs`: dùng `_mutex = new Mutex(true, "AlbionPulse", out bool isNew)` và gọi `ShutdownApplication()` an toàn khi `!isNew`.
- Kiểm tra toàn bộ solution đảm bảo không còn lệnh `Process.Kill()`.
- Bổ sung package dependency an toàn vào `AlbionDataAvalonia.csproj`.

### D. Localization Toàn diện
- Thêm các key tương ứng cho Dashboard Hero Card, Empty States, FlipProfit column headers và tooltips vào `Strings.vi-VN.axaml` và `Strings.en-US.axaml`.
- Loại bỏ toàn bộ hardcoded Vietnamese strings trong các file XAML.

---

## 3. Danh sách File ảnh hưởng
- `AlbionDataAvalonia/App.axaml.cs`
- `AlbionDataAvalonia/AlbionDataAvalonia.csproj`
- `AlbionDataAvalonia/Localization/Strings.vi-VN.axaml`
- `AlbionDataAvalonia/Localization/Strings.en-US.axaml`
- `AlbionDataAvalonia/ViewModels/MainViewModel.cs`
- `AlbionDataAvalonia/ViewModels/FlipProfitViewModel.cs`
- `AlbionDataAvalonia/Views/DashboardView.axaml`
- `AlbionDataAvalonia/Views/TradesView.axaml`
- `AlbionDataAvalonia/Views/MailsView.axaml`
- `AlbionDataAvalonia/Views/FlipProfitView.axaml`
- `AlbionDataAvalonia/Views/GatheringView.axaml`
- `AlbionDataAvalonia/Views/LegendaryView.axaml`
- `AlbionDataAvalonia/Views/LootView.axaml`
- `AlbionDataAvalonia/Views/LogsView.axaml`
- `docs/tasks/2026-08-30_ui_ux_enhance/01_plan.md`
- `docs/tasks/2026-08-30_ui_ux_enhance/03_walkthrough.md`
