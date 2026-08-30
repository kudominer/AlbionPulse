# 🧭 Nhật ký Tiến độ Dự án (Project Timeline & Agent Handover) - AlbionPulse

> **Dành cho AI Agents / Developers tiếp nhận dự án:**  
> Tài liệu này đóng vai trò là **Bản đồ tổng thể & Nhật ký bàn giao kỹ thuật** của dự án **AlbionPulse**. Tài liệu cung cấp toàn bộ bối cảnh kiến trúc, môi trường vận hành, các thay đổi đã thực hiện, các quy tắc phát triển và lộ trình các việc cần làm tiếp theo để bất kỳ AI Agent nào cũng có thể ngay lập tức tiếp quản và phát triển dự án mà không bị mất ngữ cảnh.

---

## 🏛️ 1. Bối cảnh & Kiến trúc Kỹ thuật (Project Architecture)

### A. Thông tin cốt lõi
- **Tên dự án:** `AlbionPulse` (Tách và nâng cấp từ mã nguồn mở *AlbionDataAvalonia* / *Albion Free Market Data Client*).
- **Mục đích:** Ứng dụng máy trạm hỗ trợ game thủ Albion Online: thụ động thu thập dữ liệu chợ, email, hái lượm, combat DPS, và phân tích biên độ lợi nhuận buôn bán (Flip Market) hoàn toàn cục bộ (100% Local / Offline).
- **Repository chính (Origin):** [https://github.com/kudominer/AlbionPulse](https://github.com/kudominer/AlbionPulse)
- **Upstream gốc:** `https://github.com/albion-free-market/AlbionDataAvalonia` (được cấu hình làm remote `upstream` để theo dõi bản vá gốc nếu cần).

### B. Công nghệ sử dụng (Tech Stack)
- **Runtime & Ngôn ngữ:** C# / .NET 10 (`net10.0`, `net10.0-windows`).
- **Giao diện (UI Framework):** [Avalonia UI 11.0.10](https://avaloniaui.net/) theo mô hình MVVM (`CommunityToolkit.Mvvm`).
- **Gói tin mạng (Packet Sniffing):** `SharpPcap` + `Npcap` driver bắt gói tin UDP port `5056` (Photon Protocol), giải mã qua `PhotonPackageParser` và `Albion.Network.AlbionParser`.
- **Cơ sở dữ liệu (Database):** SQLite cục bộ tại `%LocalAppData%\AFMDataClient\data\afmdataclient.db` qua Entity Framework Core (`LocalContext`).
- **Đa ngôn ngữ (Localization):** Hệ thống `DynamicResource` XAML (`Strings.vi-VN.axaml`, `Strings.en-US.axaml`) điều phối bởi `LocalizationService`.
- **Trình khởi chạy & Quản lý tiến trình (Smart Launcher):** `GameLauncherService` quản lý quét Registry, tự động phát hiện `Albion-Online.exe`, tạo Shortcut Desktop và Process Watcher định kỳ.

### C. Môi trường phát triển & Lệnh chạy (Dev Environment)
- **Đường dẫn .NET SDK 10:** `C:\Users\User\.dotnet\dotnet.exe`
- **Lệnh biên dịch kiểm tra:**
  ```powershell
  C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln
  ```
- **Thư mục binary thực thi:**
  - `AlbionDataAvalonia.Desktop\bin\Debug\net10.0-windows\win-x64\AFMDataClient.exe`
- **Lưu ý tiến trình:** Nếu gặp lỗi file lock khi build (`MSB3027: The file is locked by AFMDataClient`), kiểm tra và tắt tiến trình đang chạy:
  ```powershell
  powershell -Command "Stop-Process -Name AFMDataClient -Force -ErrorAction SilentlyContinue"
  ```

---

## 📌 2. Bảng Tổng quan Tiến độ (Milestones Overview)

| Thời gian (UTC+7) | Mốc công việc / Tính năng | Trạng thái | Commit / Kết quả |
|:---|:---|:---:|:---|
| **30/08/2026 10:30** | Khảo sát Kiến trúc Toàn diện | ✅ Hoàn thành | Phân tích 4 tầng: Mạng, DB, ViewModel, UI |
| **30/08/2026 11:00** | Cài đặt & Cấu hình .NET 10 SDK | ✅ Hoàn thành | Build thành công 0 lỗi solution gốc |
| **30/08/2026 11:30** | Khởi tạo Repo AlbionPulse & README_VI | ✅ Hoàn thành | `6a12f63`: Push bản dịch tiếng Việt lên GitHub |
| **30/08/2026 12:00** | Kiểm chứng Passive Packet Sniffing | ✅ Hoàn thành | Bắt UDP port 5056 qua Npcap, xác nhận an toàn |
| **30/08/2026 12:15** | Đề xuất 3 Phương án & Chốt Kế hoạch | ✅ Hoàn thành | Phê duyệt Phương án B (Việt hóa + UI + Flip Local) |
| **30/08/2026 12:45** | Thiết kế Module Local Flip Analyzer | ✅ Hoàn thành | Phê duyệt Kế hoạch V2 (`implementation_plan_v2...`) |
| **30/08/2026 12:55** | Triển khai Localization, Theme & Flip View | ✅ Hoàn thành | `568a691`: Hoàn tất 28 files, build 0 lỗi, push GitHub |
| **30/08/2026 13:00** | Quy chuẩn hóa IDE Global Rules | ✅ Hoàn thành | `d901548`: Tích hợp quy tắc Timeline vào `AGENTS.md` |
| **30/08/2026 13:05** | Mở rộng Timeline & Cơ chế Bàn giao Agent | ✅ Hoàn thành | `0bf5b39`, `821d114`: Hoàn thiện mục bàn giao Agent |
| **30/08/2026 13:25** | Smart Launcher, Auto-Connect & Performance Rules | ✅ Hoàn thành | Triển khai One-Click Play, Process Watcher, Shortcut Desktop & Rule tối ưu máy phổ thông |

---

## 📝 3. Chi tiết Từng Giai đoạn Phát triển (Detailed History)

### Giai đoạn 1: Tiếp nhận, Thiết lập Môi trường & Khởi tạo Repo
- Đọc hiểu luồng dữ liệu mạng qua Npcap, cài đặt .NET 10 SDK (`10.0.400`), khởi tạo repo GitHub `kudominer/AlbionPulse`.

### Giai đoạn 2: Bàn Thiết kế, Lập Kế hoạch & Chốt Phương án
- Phân tích 3 hướng tiếp cận, chốt Phương án B (Việt hóa chọn lọc, Slate Dark Theme, Phân tích Lợi nhuận Flip Market tại local).

### Giai đoạn 3: Triển khai Kỹ thuật UI & Flip Market
- Hoàn thành `LocalizationService`, `Strings.vi-VN.axaml`, `Strings.en-US.axaml`, `CurrencyFormatConverter`, `FlipRecord`, `FlipAnalyzerService` (FIFO, thuế 6.5%/13%, Cross-City), `FlipProfitViewModel` và `FlipProfitView.axaml`.

### Giai đoạn 4: Hệ sinh thái Smart Launcher & Auto-Connect
- **Bối cảnh:** Người dùng muốn app tự động bật và kết nối khi mở game để không bao giờ quên bật app.
- **Giải pháp toàn diện:**
  1. `GameLauncherService.cs`: Tự động dò tìm đường dẫn `Albion-Online.exe` qua Registry/Steam/thư mục mặc định; hỗ trợ khởi chạy game 1-chạm; tạo shortcut tiện ích ngoài Desktop (`AlbionPulse & Game.lnk`); bộ theo dõi tiến trình nền (`DispatcherTimer` 3s, CPU ~0%).
  2. `DashboardView.axaml` & `MainViewModel.cs`: Thêm **Gaming Launcher Hero Card** với đèn trạng thái game, nút "🚀 Khởi chạy Albion Online" và nút "🖥️ Tạo Shortcut".
  3. `SettingsView.axaml` & `SettingsViewModel.cs`: Thêm Card cấu hình đường dẫn game, nút tự động dò tìm và checkbox tự kết nối.
  4. Cập nhật `App.axaml.cs`: Tự động kích hoạt watcher khi mở app.
  5. Cập nhật `AGENTS.md`: Bổ sung quy tắc **Hiệu năng & Tương thích máy phổ thông** để đảm bảo app luôn mượt mà khi đóng gói Release.

---

## 🗂️ 4. Quy ước & Vị trí Lưu trữ Tài liệu Dự án

```
AlbionDataAvalonia/
├── docs/
│   ├── features.md           <-- Mô tả đặc tả cơ chế kỹ thuật các tính năng
│   ├── timeline.md           <-- File này: Nhật ký tiến độ và bàn giao tổng thể
│   └── tasks/
│       ├── 2026-08-30_vietnamese_ui_flip_profit/
│       └── 2026-08-30_smart_launcher_auto_connect/
│           ├── 01_plan.md    <-- Kế hoạch triển khai (Implementation Plan)
│           ├── 02_task.md    <-- Danh sách công việc (Task list)
│           └── 03_walkthrough.md <-- Báo cáo tổng kết nghiệm thu
├── scripts/                  <-- Chứa toàn bộ script tiện ích / patch / hotfix (KHÔNG để ở root)
```

---

## 🎯 5. Lộ trình Đề xuất cho Agent Tiếp theo (Next Steps & Backlog)

### 🔴 Ưu tiên 1: Fix Bug Mất Dữ liệu khi Disconnect / Tắt App
1. **Persist Combat DPS & Loot Tracker xuống SQLite:**
   - Tạo bảng `CombatSessions`, `CombatEncounters`, `LootItems` trong `LocalContext.cs`, tạo migration và cơ chế checkpoint định kỳ tương tự như `GatheringTrackerService`.
2. **SQLite Thread-Safety & DbContext Scope:**
   - Cấu hình `IDbContextFactory<LocalContext>` hoặc thêm cơ chế serialize ghi qua `SemaphoreSlim`.

### 🟡 Ưu tiên 2: Cải tiến UI / UX nâng cao
1. **Lịch sử Trade / Mails:** Nâng cấp bảng DataGrid của tab Trades và Mails theo phong cách Slate Theme mới, bật UI Virtualization.
2. **Thay thế CheckAppAlreadyRunning:** Thay cơ chế `Process.Kill()` bằng `Named Mutex` (`new Mutex(true, "AlbionPulse", out bool isNew)`).
3. **Cập nhật Dependencies bảo mật:** Nâng cấp `SQLitePCLRaw` và `Tmds.DBus.Protocol` lên phiên bản mới nhất đã vá lỗ hổng CVE.

---

## 🚀 6. Tình trạng Hiện tại & Bàn giao Chi tiết cho Agent Tiếp theo (Current Status & Next Actions)

> [!IMPORTANT]
> **DÀNH CHO AI AGENT TIẾP THEO:** Đọc kỹ phần này để nắm bắt ngay lập tức bối cảnh, tình trạng hiện tại và các việc cần làm tiếp theo mà không làm gián đoạn trải nghiệm của người dùng!

### A. Tình trạng Hiện tại của Dự án (Current State)
- **Đã hoàn thành 100% trong phiên này:**
  1. ✅ **Việt hóa giao diện chọn lọc:** Hoàn tất hệ thống Localization qua `Strings.vi-VN.axaml`, `Strings.en-US.axaml` và `LocalizationService.cs`.
  2. ✅ **Modern Slate/Zinc Dark Theme:** Bảng màu tối hiện đại (`#18181B`, `#202024`, `#2E2E38`, `#F59E0B`, `#10B981`).
  3. ✅ **Module Flip Market (Local Flip Profit Analyzer):** Engine FIFO, thuế 6.5%/13%, Cross-City, Closed/Open DataGrids.
  4. ✅ **Hệ sinh thái Smart Launcher & Auto-Connect:** One-click play trên Dashboard, Process Watcher tự động đánh thức sniffer khi mở game, tạo Desktop Shortcut 1-chạm, cấu hình trong Settings.
  5. ✅ **Quy tắc Tối ưu Máy Phổ thông:** Tích hợp vào `AGENTS.md` cam kết tối ưu CPU/RAM, async, virtualization sẵn sàng đóng gói GitHub Release.
  6. ✅ **Biên dịch & Đồng bộ:** Solution build thành công với .NET 10 SDK (`0 Error(s)`). Toàn bộ mã nguồn, tài liệu và artifacts đã được commit bằng tiếng Việt và push lên nhánh `master` của GitHub [kudominer/AlbionPulse](https://github.com/kudominer/AlbionPulse).

### B. Bối cảnh & Dự định Tiếp theo của User (Immediate User Intent & Next Actions)
1. **User đang kiểm thử thực tế:**
   - User đang/sẽ mở `AFMDataClient.exe` hoặc bấm nút **"🚀 Khởi chạy Albion Online"** trên Dashboard để vào game test thực tế khả năng tự động bắt dữ liệu và tạo shortcut ngoài Desktop.
2. **Kế hoạch phát triển tiếp theo khi User yêu cầu tiếp (Phase 2):**
   - **Trọng tâm 1:** Sửa triệt để bug mất dữ liệu khi văng game/reconnect bằng cách persist **Combat Tracker** và **Loot Tracker** xuống SQLite (mô hình `GatheringTrackerService`).
   - **Trọng tâm 2:** Thêm quản lý Scope / Semaphore cho `LocalContext` để bảo đảm thread-safety cho SQLite.
   - **Trọng tâm 3:** Sửa cơ chế chống chạy trùng `CheckAppAlreadyRunning()` trong `App.axaml.cs` sang `Named Mutex`.

### C. Hướng dẫn Thao tác cho Agent Tiếp theo:
- **Biên dịch thử nghiệm:** `C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln`
- **Xử lý nếu bị file lock:** `powershell -Command "Stop-Process -Name AFMDataClient -Force -ErrorAction SilentlyContinue"`
- **Quy trình làm việc chuẩn:**
  1. Lắng nghe ý tưởng -> (2) Phân tích 3 phương án -> (3) Đợi user chốt -> (4) Lên Implementation Plan artifact mới -> (5) Đợi chốt plan -> (6) Code -> (7) Cập nhật `docs/features.md` & `docs/timeline.md` (bao gồm cập nhật mục bàn giao 6 này) -> (8) Lưu artifacts vào `docs/tasks/<YYYY-MM-DD>_<Feature>/` -> (9) Commit tiếng Việt & Push sau khi `git fetch`.
