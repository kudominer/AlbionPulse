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
| **30/08/2026 13:05** | Mở rộng Timeline & Cơ chế Bàn giao Agent | ✅ Hoàn thành | `0bf5b39`: Cập nhật chi tiết bàn giao và mục Current Status |

---

## 📝 3. Chi tiết Từng Giai đoạn Phát triển (Detailed History)

### Giai đoạn 1: Tiếp nhận, Thiết lập Môi trường & Khởi tạo Repo
- **Bối cảnh:** Nhận mã nguồn dự án máy trạm đọc dữ liệu Albion Online.
- **Hành động kỹ thuật:**
  1. Đọc và phân tích luồng dữ liệu từ card mạng qua Npcap -> `NetworkListenerService` -> `AlbionParser` -> Dispatcher -> `LocalContext` (SQLite).
  2. Cài đặt .NET 10 SDK (`10.0.400`) vào thư mục `C:\Users\User\.dotnet`.
  3. Tạo file hướng dẫn tiếng Việt [README_VI.md](file:///C:/Users/User/Documents/CODE/AlbionDataAvalonia/README_VI.md).
  4. Tạo Git repository công khai mới: [kudominer/AlbionPulse](https://github.com/kudominer/AlbionPulse), đẩy toàn bộ mã nguồn lên nhánh `master`.

---

### Giai đoạn 2: Phân tích Nhu cầu & Lập Kế hoạch Kiến trúc
- **Vấn đề người dùng phản ánh:**
  - Giao diện gốc màu nâu cà phê tối (`#5D4037`), độ tương phản thấp, khó đọc text nhỏ khi chơi game đêm.
  - Không hỗ trợ tiếng Việt; các tính năng phân tích flip trade nâng cao của bản gốc bị khóa sau paywall web AFM.
  - Hiện tượng mất dữ liệu khi reconnect hoặc crash game do module Combat/Loot chỉ lưu trong RAM.
- **Quyết định kiến trúc:**
  - Chia lộ trình: Ưu tiên **Giai đoạn 1 (Việt hóa + Dark Theme + Phân tích Flip Market tại Local)** trước, sau đó triển khai **Giai đoạn 2 (Database Persistence cho Combat/Loot & SQLite scope)**.
  - Thống nhất nguyên tắc **Việt hóa có chọn lọc**: Giữ nguyên các thuật ngữ game thủ Albion sử dụng phổ biến (*Silver, Fame, DPS, Market, Flip, Tier, ROI, Caerleon...*).

---

### Giai đoạn 3: Triển khai Kỹ thuật Chi tiết

#### 1. Hệ thống Đa ngôn ngữ (Localization Subsystem)
- **Tệp mới:**
  - `AlbionDataAvalonia/Localization/LocalizationService.cs`: Service quản lý ngôn ngữ runtime qua `AvaloniaXamlLoader`.
  - `AlbionDataAvalonia/Localization/Strings.vi-VN.axaml`: ResourceDictionary tiếng Việt chuẩn.
  - `AlbionDataAvalonia/Localization/Strings.en-US.axaml`: ResourceDictionary tiếng Anh.
- **Tích hợp:**
  - `App.axaml`: MergedDictionary mặc định nạp `Strings.vi-VN.axaml`.
  - `SettingsViewModel.cs` & `SettingsView.axaml`: Thêm RadioButtons cho phép chuyển đổi tức thì giữa Tiếng Việt và English, lưu giá trị vào `UserSettings.Language`.

#### 2. Nâng cấp Giao diện Slate/Zinc Dark Theme
- **Bảng màu:** Cập nhật `App.axaml` thay thế theme nâu bằng Dark Modern Theme:
  - Background chính: `#18181B` / Thẻ Card: `#202024` / Viền: `#2E2E38`.
  - Accent Gold: `#F59E0B` / Profit Green: `#10B981` / Loss Red: `#EF4444`.
- **Tệp mới:** `AlbionDataAvalonia/Converters/CurrencyFormatConverter.cs` hỗ trợ format số tiền có phân cách hàng nghìn (`+1,250,000 Silver`, `Signed`, `Compact`).

#### 3. Module Phân tích Lợi nhuận Flip (Local Flip Analyzer)
- **Tệp mới:**
  - `AlbionDataAvalonia/Network/Models/FlipRecord.cs`: Khai báo `ClosedFlip` (đã chốt lời/lỗ), `OpenFlip` (hàng tồn kho chưa bán), `FlipSummary` (tổng kết chỉ số tài chính).
  - `AlbionDataAvalonia/Network/Services/FlipAnalyzerService.cs`: Engine khớp lệnh FIFO (First-In, First-Out). Ghép các đơn Mua với đơn Bán theo thời gian tăng dần; tự động trừ thuế sàn (6.5% với Premium hoặc 13.0% không Premium); hỗ trợ toggle **Cross-City Flips** (ghép mua ở TP này bán ở TP khác); tự động nhận diện danh sách thành phố có phát sinh giao dịch.
  - `AlbionDataAvalonia/ViewModels/FlipProfitViewModel.cs`: ViewModel quản lý tải dữ liệu, bộ lọc thời gian (Today/7D/30D/All), lọc địa điểm, tìm kiếm item, và chuyển đổi giữa 2 tab Closed/Open.
  - `AlbionDataAvalonia/Views/FlipProfitView.axaml` & `.cs`: Giao diện hiển thị 4 Card thống kê (Tổng lãi ròng, ROI %, Win Rate %, Vốn tồn kho), thanh điều khiển lọc và DataGrid hiển thị thông tin trực quan.
- **Tích hợp:** Đăng ký Singleton trong `App.axaml.cs` và thêm nút điều hướng **Flip Market** vào `MainViewModel.cs` / `MainView.axaml`.

---

## 🗂️ 4. Quy ước & Vị trí Lưu trữ Tài liệu Dự án

Bắt buộc tuân thủ cấu trúc thư mục sau trong suốt quá trình phát triển:

```
AlbionDataAvalonia/
├── docs/
│   ├── features.md           <-- Mô tả đặc tả cơ chế kỹ thuật các tính năng
│   ├── timeline.md           <-- File này: Nhật ký tiến độ và bàn giao tổng thể
│   └── tasks/
│       └── <YYYY-MM-DD>_<Tên_Tính_Năng>/
│           ├── 01_plan.md    <-- Kế hoạch triển khai (Implementation Plan)
│           ├── 02_task.md    <-- Danh sách công việc (Task list)
│           └── 03_walkthrough.md <-- Báo cáo tổng kết nghiệm thu
├── scripts/                  <-- Chứa toàn bộ script tiện ích / patch / hotfix (KHÔNG để ở root)
```

---

## 🎯 5. Lộ trình Đề xuất cho Agent Tiếp theo (Next Steps & Backlog)

Dưới đây là các hạng mục kỹ thuật quan trọng cần triển khai trong các phiên tiếp theo:

### 🔴 Ưu tiên 1: Fix Bug Mất Dữ liệu khi Disconnect / Tắt App
1. **Persist Combat DPS & Loot Tracker xuống SQLite:**
   - Hiện tại: `CombatTrackerService` và `LootTrackerService` chỉ lưu in-memory. Khi game disconnect / reconnect (`JoinResponse`), `PlayerState` reset dẫn đến mất sạch dữ liệu phiên chơi.
   - Giải pháp: Thêm bảng `CombatSessions`, `CombatEncounters`, `LootItems` vào `LocalContext.cs`, tạo migration và cơ chế checkpoint định kỳ tương tự như `GatheringTrackerService`.
2. **SQLite Thread-Safety & DbContext Scope:**
   - Hiện tại: Các service tự `new LocalContext()` không qua DI scope, có nguy cơ `database is locked` khi ghi đồng thời.
   - Giải pháp: Cấu hình `IDbContextFactory<LocalContext>` hoặc thêm cơ chế serialize ghi qua `SemaphoreSlim`.

### 🟡 Ưu tiên 2: Cải tiến UI / UX nâng cao
1. **Lịch sử Trade / Mails:** Nâng cấp bảng DataGrid của tab Trades và Mails theo phong cách Slate Theme mới, thêm bộ lọc nâng cao theo Tier, Enchantment.
2. **Thay thế CheckAppAlreadyRunning:** Thay cơ chế `Process.Kill()` bằng `Named Mutex` (`new Mutex(true, "AlbionPulse", out bool isNew)`) để tránh race condition khi khởi động.
3. **Cập nhật Dependencies bảo mật:** Nâng cấp `SQLitePCLRaw` và `Tmds.DBus.Protocol` lên phiên bản mới nhất đã vá lỗi bảo mật (xóa các cảnh báo NU1903).

---

## 🚀 6. Tình trạng Hiện tại & Bàn giao Chi tiết cho Agent Tiếp theo (Current Status & Next Actions)

> [!IMPORTANT]
> **DÀNH CHO AI AGENT TIẾP THEO:** Đọc kỹ phần này để nắm bắt ngay lập tức bối cảnh, tình trạng hiện tại và các việc cần làm tiếp theo mà không làm gián đoạn trải nghiệm của người dùng!

### A. Tình trạng Hiện tại của Dự án (Current State)
- **Đã hoàn thành 100% trong phiên này:**
  1. ✅ **Việt hóa giao diện chọn lọc:** Hoàn tất hệ thống Localization qua `Strings.vi-VN.axaml`, `Strings.en-US.axaml` và `LocalizationService.cs`. Giữ nguyên thuật ngữ game chuẩn (*Silver, Fame, DPS, Market, Flip, Tier, ROI...*).
  2. ✅ **Modern Slate/Zinc Dark Theme:** Bảng màu tối hiện đại (`#18181B`, `#202024`, `#2E2E38`, `#F59E0B`, `#10B981`) tương phản cao, dễ đọc số liệu khi chơi game ban đêm.
  3. ✅ **Module Flip Market (Local Flip Profit Analyzer):** Xây dựng hoàn chỉnh Engine khớp lệnh FIFO, tự động trừ thuế (6.5% / 13%), hỗ trợ lọc Cross-City, hiển thị 2 bảng dữ liệu *Đã chốt (Closed)* và *Hàng tồn kho (Open Inventory)* kèm 4 thẻ Card chỉ số tài chính.
  4. ✅ **Biên dịch & Đồng bộ:** Solution build thành công với .NET 10 SDK (`0 Error(s)`). Toàn bộ mã nguồn, tài liệu và artifacts đã được commit bằng tiếng Việt và push lên nhánh `master` của GitHub [kudominer/AlbionPulse](https://github.com/kudominer/AlbionPulse).

### B. Bối cảnh & Dự định Tiếp theo của User (Immediate User Intent & Next Actions)
1. **User đang kiểm thử thực tế trong game:**
   - User đang/sẽ khởi chạy ứng dụng `AFMDataClient.exe` cùng với game *Albion Online* để trải nghiệm giao diện tiếng Việt, kiểm tra độ mượt của theme mới và test tính năng tự động ghi nhận các giao dịch mua/bán vào tab **Flip Market**.
2. **Kế hoạch phát triển tiếp theo khi User yêu cầu tiếp (Phase 2):**
   - **Trọng tâm 1:** Sửa triệt để bug mất dữ liệu khi văng game/reconnect bằng cách persist **Combat Tracker** và **Loot Tracker** xuống SQLite (tham khảo mô hình `GatheringTrackerService`).
   - **Trọng tâm 2:** Thêm quản lý Scope / Semaphore cho `LocalContext` để bảo đảm thread-safety cho SQLite.
   - **Trọng tâm 3:** Sửa cơ chế chống chạy trùng `CheckAppAlreadyRunning()` trong `App.axaml.cs` sang `Named Mutex`.

### C. Hướng dẫn Thao tác cho Agent Tiếp theo:
- **Biên dịch thử nghiệm:** `C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln`
- **Xử lý nếu bị file lock:** `powershell -Command "Stop-Process -Name AFMDataClient -Force -ErrorAction SilentlyContinue"`
- **Quy trình làm việc chuẩn:**
  1. Lắng nghe ý tưởng -> (2) Phân tích 3 phương án -> (3) Đợi user chốt -> (4) Lên Implementation Plan artifact mới -> (5) Đợi chốt plan -> (6) Code -> (7) Cập nhật `docs/features.md` & `docs/timeline.md` (bao gồm cập nhật mục bàn giao 6 này) -> (8) Lưu artifacts vào `docs/tasks/<YYYY-MM-DD>_<Feature>/` -> (9) Commit tiếng Việt & Push sau khi `git fetch`.
