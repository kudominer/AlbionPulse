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
| **30/08/2026 15:00** | Thiết lập điều phối 2 Agent (Leader+QC) | ✅ Hoàn thành | Worktree Agy/Omp, RULES_AGY.md, RULES_OMP.md, luồng prompt→báo cáo |
| **30/08/2026 15:30** | Vòng 1: SQLite Thread-Safety + Combat/Loot Persistence | ✅ Hoàn thành | `5c710a1` (Agy): `DbWriteLock`, WAL mode, persist Combat/Loot |
| **30/08/2026 15:30** | Vòng 1: UI/UX Nâng cao (Slate, Virtualization, Mutex) | ✅ Hoàn thành | `1735838` (Omp): Slate DataGrid, Dashboard Hero Card, Named Mutex |
| **30/08/2026 16:00** | Merge Vòng 1 lên master | ✅ Hoàn thành | `6e2ee8c`: Build 0 Error |
| **30/08/2026 16:30** | Thiết lập Chính sách Compliance & Ban-Risk | ✅ Hoàn thành | `69f02dd`: Cắm AGENTS.md, RULES, `docs/compliance.md` |
| **30/08/2026 17:30** | Vòng 2 (Compliance): Tắt hoàn toàn Upload | ✅ Hoàn thành | `9c7b2c4` (Agy) + `9478615` (Omp), merge `067a864`: Build 0 Error, app KHÔNG còn gửi dữ liệu lên |
| **30/08/2026 18:00** | Fix "Fail all" giá Market trên Dashboard | ✅ Hoàn thành | `4febf33`: Đếm số item có giá từ cache game (bỏ phụ thuộc upload/login), build 0 Error |
| **30/08/2026 19:00** | Flip Maker — Bảng Chợ Cross-Market (tab mới "Quét chợ") | ✅ Hoàn thành | `62689d5` (merge): `598fee2` (Agy-data) + `a98dad5` (Omp-UI), build 0 Error |
| **30/08/2026 19:30** | Thêm `CLAUDE.md` mào đầu tự động giữ ngữ cảnh phiên | ✅ Hoàn thành | `3fbc0b1`: tự đọc `docs/timeline.md` + `docs/compliance.md` mỗi phiên, ghi quy trình Leader+Agy/Omp & lệnh build, push origin |
| **30/08/2026 20:15** | Fix Flip Maker "Quét chợ" (đúng chiều arbitrarge) + Dashboard thành chỉ số Market offline | ✅ Hoàn thành | `c1249f2`: Sửa `MarketArbitrageService` (mua rẻ→bán đắt), bỏ thống kê upload vô nghĩa trên Tổng quan, build 0 Error |
| **30/08/2026 21:45** | Fix tận gốc "Quét chợ vẫn trống" — default chiều AFM + cache đủ 2 phía | ✅ Hoàn thành | `???`: Default mua/bán đổi sang Mua=Caerleon(3005)/Bán=BlackMarket(3003) + cache 20000 FIFO thật (chống đá nhau offers/requests), sửa luôn cả `UserSettings.json`, build 0 Error |
| **30/08/2026 23:20** | Fix lần 3 "Quét chợ vẫn trống" — race khởi động: dropdown dựng TRƯỚC khi danh sách địa điểm tải xong | ✅ Hoàn thành | `8f0fbf7`: thêm event `AlbionLocations.LocationsReady` → `FlipProfitViewModel` repin dropdown + fallback parse số; build 0 Error |
| **31/08/2026 01:15** | "Quét chợ" hiện TẤT CẢ items đã quét (không lọc theo lãi/thiếu 1 phía) | ✅ Hoàn thành | `bff3440`: bỏ filter `netProfit>0` + thiếu 1 phía → item 1 chợ vẫn hiện tên+giá; build 0 Error |
| **31/08/2026 08:00** | Fix giá "Quét chợ" sai ×10.000 lần (hiện 477 tỷ thay vì 47 triệu) | ✅ Hoàn thành | `3531d5c`: `MarketOrder.UnitPriceSilver` lưu đơn vị gốc (= silver×10.000) như `Trade.cs`; scanner chia `/10_000` khi nạp giá → cột Giá Mua/Bán/Lãi/ROI đúng silver; build 0 Error |
| **31/08/2026 (chiều)** | Công thức lãi ròng rõ nghĩa hơn (kết quả không đổi) | ✅ Hoàn thành | `3c2d896`: `NetProfit = Sell×0.935 − Buy` thay vì `(Sell−Buy) − Sell×6.5%`; cùng giá trị, minh bạch hơn; build 0 Error |
| **31/08/2026 (chiều)** | Chống treo/crash khi lướt chợ quá nhanh (burst packet) | ✅ Hoàn thành | `7357105`: debounce 250ms cho scanner & thống kê Market; build 0 Error |
| **03/12/2026 04:15** | Khắc phục toàn diện Data/Backend/Frontend, lưu cache chợ bền vững, khóa Auto-Updater upstream & Bộ Icon AlbionPulse mới (Phương án B) | ✅ Hoàn thành | `4eb60ad`: build 0 Error, push `origin/master` |
| **03/12/2026 04:38** | Fix triệt để ngốn 39.3% CPU idle, `Application Hang`, crash mở đúp shortcut (`Dispatcher shut down`) & vòng lặp restart Npcap 5 phút | ✅ Hoàn thành | `4595243`: build 0 Error, push `origin/master` |
| **03/12/2026 11:28** | Chuẩn hóa Launcher chính thức (`AlbionLauncher.exe`) & Gỡ bỏ hoàn toàn Quét tiến trình game (Phương án A + C — Tối đa Compliance BattlEye) | ✅ Hoàn thành | Xóa 100% Process Watcher & P/Invoke khỏi `GameLauncherService`; tự động chuyển `game\Albion-Online.exe` → `launcher\AlbionLauncher.exe`; chặn mở thẳng file game; thêm cảnh báo BattlEye trong Settings; Hero Card đọc thụ động từ `PlayerState.IsInGame`; build 0 Error |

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

### Giai đoạn 5: Thiết lập Điều phối 2 Agent & Vòng 1 (SQLite + UI/UX)
- **Bối cảnh:** User muốn vận hành dự án qua **herdr** với Claude Code làm **Leader + Planner + QC**, điều phối 2 Agent: **Agy** (Data/Backend) và **Omp** (UI/UX), mỗi Agent một worktree/branch riêng.
- **Triển khai Vòng 1:**
  1. ✅ **Agy (Data/Backend)** — SQLite Thread-Safety toàn cục: mở rộng `LocalContext.DbWriteLock` (SemaphoreSlim) cho ~100% writer, bật **WAL mode** + `busy_timeout`, kế thừa & sửa persist **Combat/Loot Tracker** (checkpoint, recovery, upsert). Commit `5c710a1`.
  2. ✅ **Omp (UI/UX)** — Slate Theme đồng bộ DataGrid + **UI Virtualization**, Dashboard **Gaming Launcher Hero Card** + Empty States, thay `Process.Kill()` bằng **Named Mutex**, Localization đủ vi/en. Commit `1735838`.
  3. ✅ QC qua Git (không file chồng nhau, build 0 Error), merge `6e2ee8c`.

### Giai đoạn 6: Chính sách Compliance & Vòng 2 (Tắt Hoàn Toàn Upload)
- **Bối cảnh & quyết định của User:** User lo ngại rủi ro bị SBI (Sandbox Interactive) nghi ngờ / ban account. Yêu cầu hợp pháp hóa app tối đa, áp dụng cho **mọi tính năng hiện tại và tương lai**. Khi được giải thích dễ hiểu, User chốt: **"Tắt hoàn toàn dữ liệu gửi lên, giữ nguyên dữ liệu tải về"**; và về giao diện: **"Xóa hẳn mục Uploads"**.
- **Chính sách cắm vào:** `AGENTS.md` (repo + `.gemini/config`), `RULES_AGY.md`, `RULES_OMP.md`, `docs/compliance.md`. 3 điều **TUYỆT ĐỐI CẤM**: inject/hook/đọc bộ nhớ game, auto-click/bot/macro, gửi/inject packet. Chỉ capture thụ động `DeviceModes.None`. Upload opt-in (mặc định TẮT). Rào chặn QC: tính năng nhạy cảm → hỏi chủ dự án trước.
- **Triển khai Vòng 2:**
  1. ✅ **Agy** — Vô hiệu hóa 100% luồng **gửi dữ liệu lên** tại 2 cổng trung tâm `AFMUploader.cs` + `Uploader.cs` (chuyển mọi `Upload(...)`/`UploadData`/`UploadWithPow` thành no-op, bỏ giải PoW), khóa cứng `UploadSpecsToAfm = false`. **Giữ nguyên toàn bộ tải về** (GET: giá, ảnh, mob, map, update check). Commit `9c7b2c4`.
  2. ✅ **Omp** — **Xóa hẳn** tab "Uploads" & "Sharing" khỏi `SettingsView.axaml`, dọn code-behind + ViewModel (bỏ timer PoW). Commit `9478615`.
  3. ✅ QC: grep xác nhận **không còn `.PostAsync`/`.PutAsync`/`.PatchAsync`** trong toàn bộ `Network/`; dữ liệu tải về giữ nguyên; build master **0 Error**. Merge `067a864`.

### Giai đoạn 7: Khắc phục Toàn diện Data/Backend/Frontend, Lưu Cache Bền vững, Khóa Auto-Updater Upstream & Bộ Icon AlbionPulse Mới (Phương án B — 03/12/2026)
- **Tầng Data & Backend:**
  1. `MarketOrder.cs`, `AuctionGetOffersResponseHandler.cs`, `AuctionGetRequestsResponseHandler.cs`: sửa race condition gán `LocationId`, đồng thời gắn `CapturedAtUtc` và `ServerId` **trước** khi gọi `AddMarketOrdersToCache(...)`.
  2. `TradeService.cs`: bọc đồng bộ hóa `_marketCacheLock` cho `marketOrdersCache` + `orderInsertionOrder` (fix crash đa luồng), bổ sung bộ đếm O(1) `GetMarketOrderStats()`, lọc TTL 60 phút & `ServerId`, và lưu bền vững atomic snapshot JSON tại `%LocalAppData%\AFMDataClient\data\market-orders-cache.json` (auto-save debounce 15s + flush khi thoát, không cần EF migration).
  3. `ArbitrageOpportunity.cs` & `MarketArbitrageService.cs`: hỗ trợ thuế Premium (6.5%) / Non-Premium (10.5%), `SearchText`, `OnlyProfitable`, `FreshnessText`, và giữ thứ tự ưu tiên món đủ 2 phía (`HasBothSides`).
  4. `GameLauncherService.cs`: gỡ bỏ `TryCapturePathFromProcess` (`process.MainModule` — tăng chuẩn Compliance với BattlEye), `Dispose()` mọi `Process` handle, chuyển poll 3s sang `System.Threading.Timer` nền và implement `IDisposable`.
- **Tầng Frontend, ViewModels & Dọn Code Chết:**
  5. `ProfitBrushConverter.cs` + `FlipProfitView.axaml` + `FlipProfitViewModel.cs`: chuyển `Compute()` sang `Task.Run(...)`, debounce nền an toàn (`Interlocked.Exchange` + `Dispose`), chỉ chạy scanner khi tab đang mở, sửa `AvgRoiPercent`/`BestNetProfitSilver` chỉ tính nhóm đủ 2 phía, tô màu xanh/đỏ/xám cho lãi/lỗ, kết nối `SearchText` (debounce 150ms) & nút Refresh theo tab, thêm checkbox thuế Premium/Chỉ hiện có lãi và cột Độ mới.
  6. `MainViewModel.cs`, `DashboardView.axaml`, `MainWindow.axaml`, `Strings.*.axaml`: Dashboard đọc bộ đếm O(1) `GetMarketOrderStats()` qua debounce nền; bỏ trùng emoji `🚀` trên nút Play; đổi splash text thành `"Starting AlbionPulse…"`; thêm key song ngữ vi/en.
  7. `SettingsViewModel.cs`: dọn ~500 dòng code chết Vòng 2 (PoW stats, `SharedUsers`, `PrivateOrderShareEntryViewModel`).
- **Phát hiện & Vá lỗi Chí mạng Auto-Updater Upstream:**
  8. `DefaultAppSettings.json`, `SettingsManager.cs`, `App.axaml.cs`, `ClientUpdater.cs`: phát hiện trong log runtime rằng bộ tự cập nhật gốc tải bản upstream `JPCodeCraft/AlbionDataAvalonia v0.60.0.0` sau 6 giây khởi động rồi tự cài đè (vừa bật lại upload trái Compliance vừa crash vì lệch migration SQLite). Đã xóa URL updater upstream, khóa tải `DefaultAppSettings.json` từ CDN upstream, và chỉ kích hoạt `_updateTimer` khi có URL fork riêng.
- **Bộ Icon AlbionPulse Mới & Xóa Icon Cũ:**
  9. Sinh bộ icon mới (`albionpulse.png`, multi-size `albionpulse.ico`, `albionpulse.icns`) bằng `scripts/generate_app_icons.ps1`; xóa sạch 6 file icon cũ (`afm-logo.*`, `albiondata-client.*`, `logo.ico`, `logo.icns`); gắn `<ApplicationIcon>` vào `AlbionDataAvalonia.Desktop.csproj`; cập nhật toàn bộ Window/Tray/ShareCard/Installer/macOS và Desktop shortcut.

### Giai đoạn 8: Fix Triệt để Lỗi Treo (`Application Hang`), Ngốn 39.3% CPU Idle & Crash Mở Đúp Shortcut (03/12/2026)
- **Phát hiện từ đo đạc thực tế & Windows Event Log:**
  1. **UI + Compositor ngốn 39.3% của 1 nhân CPU khi idle (`MainWindow.axaml`):** `ProgressBar IsIndeterminate="True"` chạy animation 60 FPS vĩnh viễn dù lớp splash đã ẩn (`IsInitializing = false`), dẫn tới `Application Hang` lúc 04:27:58. Đã sửa thành `IsIndeterminate="{Binding IsInitializing}"` (và sửa tương tự ở `LegendarySaleWindow`).
  2. **Crash `Dispatcher shut down` khi mở lại shortcut `AlbionPulse & Game` (`App.axaml.cs` + `Program.cs`):** `CheckAppAlreadyRunning()` chạy trong `App.Initialize()` gọi `desktop.Shutdown()` trước khi `Dispatcher.MainLoop` bắt đầu. Đã chuyển kiểm tra Named Mutex (`App.TryAcquireSingleInstance()`) lên `Program.Main()` (cả Windows/Linux/macOS) kết hợp `EventWaitHandle` (`AlbionPulse_ShowWindowSignal`) để tự gọi cửa sổ đang chạy lên tiền cảnh và thoát sạch với `ExitCode = 0`.
  3. **Vòng lặp đóng/mở Npcap mỗi 5 phút (`IdleService.cs`):** Khi `LastPacketTime == DateTime.MinValue`, điều kiện idle `> 20 phút` luôn đúng. Đã theo dõi `lastIdleResetUtc` và đổi `Thread.Sleep` sang `await Task.Delay(..., ct)`.
  4. **Tối ưu CPU & chống nghẽn UI:** `GameLauncherService` chuyển sang `CreateToolhelp32Snapshot` 1 lượt quét (0 handle vào game, ~0% CPU); `Uploader.ProcessItemsAsync` đổi từ polling 100ms sang `SemaphoreSlim`; `MainViewModel.LaunchGame()` / `ScanGame()` chạy bất đồng bộ qua `Task.Run`.
- **Kết quả đo thực tế (`PID 24876`):** CPU idle giảm từ **39.3% → ~5.7% của 1 nhân (~0.28% tổng CPU hệ thống)**, UI thread `0.0ms` idle; mở đúp shortcut thoát sạch `ExitCode = 0`, 0 `startup-crash.txt`, 0 `Application Hang`.

### Giai đoạn 9: Chuẩn hóa Launcher Chính thức & Gỡ bỏ Hoàn toàn Quét Tiến trình Game (Phương án A + C — 03/12/2026)
- **Bối cảnh:** Khi chơi game, BattlEye báo ngắt kết nối (*"Please make sure you launch Albion Online through the game launcher! Reason: Disallowed Program [Virtual Machine]"*). Rà soát cho thấy: (a) phía Windows đang bật Hypervisor (`HvHost` Running + `codex-windows-sandbox-service`) gây lỗi `[Virtual Machine]`; (b) phía code `AlbionPulse`, `GameLauncherService` đang ưu tiên `game\Albion-Online.exe` thay vì `launcher\AlbionLauncher.exe` và vẫn chạy timer quét tiến trình 3s.
- **Triển khai kết hợp Phương án A + C (100% hợp pháp, không bypass BattlEye):**
  1. `GameLauncherService.cs`: gỡ bỏ 100% Process Watcher, `CreateToolhelp32Snapshot`, `Process.GetProcessesByName`, timer 3s và `IDisposable` (zero process query). Chuẩn hóa chỉ tìm/mở `launcher\AlbionLauncher.exe`, thêm `IsDirectGameClientPath()` + `NormalizeConfiguredLauncherPath()` tự động chuyển cấu hình cũ sang `AlbionLauncher.exe` và chặn mở thẳng `Albion-Online.exe`.
  2. `App.axaml.cs`: thay `StartProcessWatcher()` bằng `NormalizeConfiguredLauncherPath()`.
  3. `MainViewModel.cs` & `DashboardView.axaml`: gỡ nút 🔍 Quét tiến trình; đèn trạng thái Hero Card đọc hoàn toàn thụ động từ `_playerState.IsInGame`.
  4. `SettingsViewModel.cs`, `SettingsView.axaml`, `Strings.*.axaml`: gỡ checkbox Auto-Connect Watcher, thêm khung cảnh báo BattlEye (`IsDirectGameExeWarningVisible`) và mô tả chế độ nghe mạng thụ động.
- **Kết quả:** Grep xác nhận 0 lệnh quét tiến trình trong `Launcher/`, 0 `Post/Put/Patch` trong `Network/`, build **0 Error**.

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
- **Đã hoàn thành 100% trong phiên này (UI/Feature cơ bản):**
  1. ✅ **Việt hóa giao diện chọn lọc:** Hoàn tất hệ thống Localization qua `Strings.vi-VN.axaml`, `Strings.en-US.axaml` và `LocalizationService.cs`.
  2. ✅ **Modern Slate/Zinc Dark Theme:** Bảng màu tối hiện đại (`#18181B`, `#202024`, `#2E2E38`, `#F59E0B`, `#10B981`).
  3. ✅ **Module Flip Market (Local Flip Profit Analyzer):** Engine FIFO, thuế 6.5%/13%, Cross-City, Closed/Open DataGrids.
  4. ✅ **Hệ sinh thái Smart Launcher & Auto-Connect:** One-click play trên Dashboard, Process Watcher tự động đánh thức sniffer khi mở game, tạo Desktop Shortcut 1-chạm, cấu hình trong Settings.
  5. ✅ **Quy tắc Tối ưu Máy Phổ thông:** Tích hợp vào `AGENTS.md` cam kết tối ưu CPU/RAM, async, virtualization sẵn sàng đóng gói GitHub Release.
- **Đã hoàn thành Vòng 1 (Điều phối 2 Agent — Data + UI):**
  6. ✅ **SQLite Thread-Safety toàn cục:** `LocalContext.DbWriteLock` cho ~100% writer, **WAL mode** + `busy_timeout`, persist **Combat/Loot** (checkpoint, recovery, upsert). (Agy, merge `6e2ee8c`)
  7. ✅ **UI/UX nâng cao:** Slate DataGrid + UI Virtualization, Dashboard Gaming Launcher Hero Card + Empty States, **Named Mutex** chống chạy trùng, Localization đủ vi/en. (Omp)
- **Đã hoàn thành Vòng 2 (Chính sách Compliance — BẮT BUỘC duy trì):**
  8. ✅ **Tắt hoàn toàn dữ liệu gửi lên:** `AFMUploader.cs` + `Uploader.cs` thành no-op (mọi `Upload`/`UploadData`/`UploadWithPow` không gửi HTTP, bỏ giải PoW); `UploadSpecsToAfm` khóa cứng `false`. **Giữ nguyên 100% dữ liệu tải về** (GET: giá, ảnh, mob, map, update check). (Agy, merge `067a864`)
  9. ✅ **Xóa hẳn mục "Uploads"/"Sharing"** khỏi giao diện Cài đặt; dọn code-behind & ViewModel (bỏ timer PoW). (Omp)
  10. ✅ **Chính sách Albion Compliance & Ban-Risk** được cắm vào `AGENTS.md` (repo + `.gemini/config`), `RULES_AGY.md`, `RULES_OMP.md`, `docs/compliance.md` — áp dụng **mọi tính năng hiện tại & tương lai**, mọi phiên, mọi Agent.
- **Đã hoàn thành Hotfix (sau Vòng 2):**
  11. ✅ **Fix "Fail all" giá Market trên Dashboard:** Nguyên nhân — con số "số item đã lấy được giá" (`PrivateUploadedItemEstimatedMarketValuesCount`) trước đây tăng **chỉ khi upload EMV thành công**; sau khi tắt upload thành no-op (trả `Failed`), handler đếm thoát sớm nên con số kẹt ở `0` → biểu hiện "fail all". Đã chuyển sang **đếm trực tiếp từ cache `ItemEstimatedMarketValueService`** (dữ liệu game vẫn về độc lập với login/upload). Không phụ thuộc đăng nhập, không cần bật lại upload — giữ 100% tuân thủ. Commit `4febf33`, build 0 Error.
- **Đã hoàn thành Tính năng mới (sau Vòng 2):**
  12. ✅ **Flip Maker — Bảng Chợ Cross-Market (tab "Quét chợ"):** Thêm **tab thứ 3** cạnh Closed/Open Flips hiện có. Quét các **Buy Order** (`AuctionType.request`) và **Sell Order** (`AuctionType.offer`) bắt thụ động từ game để tìm cơ hội arbitrage giữa 2 chợ — mua giá rẻ tại 1 market (mặc định **Black Market** id 3003), bán giá cao tại 1 market khác (mặc định **Caerleon Market** id 3005). Có chọn Buy/Sell location (từ `AlbionLocations.GetMarketLocations()`), sort theo **Lợi nhuận tuyệt đối** hoặc **ROI %**, tự cập nhật khi dữ liệu market mới về + nút 🔄 Refresh. Thuế/phí áp `6.5%` trên giá bán. **Chỉ đọc dữ liệu capture thụ động — không gọi mạng, không bật lại upload** (tuân thủ tuyệt đối). Files: `TradeService` (cache 5000 + event + snapshot), `MarketArbitrageService` (mới), `ArbitrageOpportunity` (mới), `FlipProfitViewModel`, `FlipProfitView.axaml`, `UserSettings`. Merge `62689d5`, build 0 Error.
- **Đã thêm Cơ chế giữ ngữ cảnh cho phiên sau (sau Vòng 2):**
  13. ✅ **`CLAUDE.md` mào đầu tự động:** Claude Code **tự động đọc** file ở gốc repo mỗi phiên mới → trỏ thẳng vào `docs/timeline.md` + `docs/compliance.md`, ghi rõ lệnh build (đường dẫn dotnet + xử lý file-lock), quy trình **Leader + Agy/Omp** (dùng sub-agent qua Agent tool, Leader tự fix nhỏ, Leader viết timeline), cam kết compliance (upload luôn tắt, không gọi mạng), trạng thái hiện tại & backlog. **Kết quả:** mở phiên mới là tự nắm bối cảnh, không cần nhắc tay. Commit `3fbc0b1`, push origin.
- **Đã sửa lỗi sau khi user kiểm thử thực tế (Leader tự fix — fix nhỏ/logic rõ):**
  14. ✅ **Fix Flip Maker "Quét chợ" đúng chiều arbitrage:** Trước đây `MarketArbitrageService.Compute()` **đảo ngược** — ở chợ MUA lại lấy lệnh mua (request) **đắt nhất**, ở chợ BÁN lại lấy lệnh bán (offer) **rẻ nhất** → "mua mắc, bán rẻ" → bảng Quét chợ gần như luôn trống dù dữ liệu chợ về đầy đủ (log: `Added N market orders to cache`). Đã sửa đúng mô hình AFM flipper: chợ MUA lấy **offer rẻ nhất** (giá trả khi mua), chợ BÁN lấy **request đắt nhất** (giá nhận khi bán); `NetProfit = Sell − Buy − phí bán 6.5%`; `ROI = NetProfit / Buy × 100`. Hoàn toàn local, không gọi mạng (vẫn tuân thủ compliance). Commit `c1249f2`.
  14b. ✅ **Fix tận gốc "Quét chợ vẫn trống" (sau khi user test lần 2):** 2 nguyên nhân thực tế phát hiện từ log: (a) **Default chiều sai** — game KHÔNG gửi `LocationId` trong gói chợ; handler gán location **theo vị trí nhân vật lúc lướt** → data bắt được là **offers tại Caerleon Market + requests tại Black Market** (đúng chiều mua chợ TP → bán BM), nhưng app mặc định Mua=3003/Bán=3005 ngược chiều → filter chéo rớt hết. Đã đổi default Mua=**Caerleon(3005)**/Bán=**Black Market(3003)**, sửa cả `UserSettings.json` đang lưu giá trị cũ. (b) **Cache 5000 FIFO đá nhau** — khi lướt cả 2 chợ (hàng nghìn offers + requests), cache tràn 5000 và evict `Keys.FirstOrDefault()` vốn **ngẫu nhiên** trên ConcurrentDictionary → mất một phía. Đã tăng cap lên **20000** và thêm **queue FIFO thật** (`orderInsertionOrder`) để evict đúng lệnh cũ nhất, giữ được cả offers + requests.
  15. ✅ **Thay thống kê upload hết nghĩa trên "Tổng quan" bằng chỉ số Market offline:** Sau khi Vòng 2 tắt upload (no-op trả `Failed`), các ô "Thành công/Thất bại/Hàng đợi/Tác vụ chạy" trên Dashboard **không bao giờ có "Success"**, chỉ tích `Fail` vô hạn khi lướt chợ — gây hiểu nhầm "app hỏng". Đã bỏ 2 khu "Public Data / Private Data" + 2 ô "Queue/Running", thay bằng **Thống kê Market offline**: số lệnh bán (offers) / lệnh mua (requests) / tổng lệnh đang cache (đếm từ `TradeService.GetMarketOrdersSnapshot()`), giữ ô EMV (đã đếm từ cache). Có đèn xanh "Đang bắt dữ liệu chợ" + dòng trạng thái chờ game. Tất cả chỉ đọc cache cục bộ — không gọi mạng.
	  15b. ✅ **Fix lần 3 "Quét chợ vẫn trống" — race khởi động (sau khi user test lần 3):** Dù dữ liệu scan đầy đủ (cache 3.257+ lệnh, có cả offers@Caerleon lẫn requests@BM), tab vẫn trống và **2 dropdown "Mua tại"/"Bán tại" để trống/đen**; diagnostic `Market arbitrage: computed...` **không bao giờ xuất hiện** → `Compute()` chưa từng được gọi với ID hợp lệ. **Nguyên nhân gốc:** `AlbionLocations` tải CDN **bất đồng bộ SAU shell** (`Task.WhenAll(Task.Run(AlbionLocations.InitializeAsync))`), trong khi `FlipProfitViewModel` được dựng **LÚC shell** và constructor chạy `InitializeScanner()` ngay → đọc danh sách chợ lúc còn **rỗng** → `SelectedBuyLocation`/`SelectedSellLocation = ""` → mọi `LoadScannerAsync()`: `GetSelectedMarketId("")` = null → return sớm với `Opportunities = []` mãi mãi. **Fix:** thêm **event `AlbionLocations.LocationsReady`** phát khi `InitializeAsync()` kết thúc; `FlipProfitViewModel` subscribe và **repin dropdown + khôi phục selection (3005/3003)**; `GetSelectedMarketId` thêm fallback **parse số**. Không gọi mạng thêm, vẫn tuân thủ compliance. Chi tiết: `docs/tasks/2026-08-30_fix_scanner_still_empty/04_plan_round3.md`.
- **Đã hoàn thành Giai đoạn 7 (03/12/2026 — Phương án B Toàn diện & Icon Mới):**
  16. ✅ **Data & Backend:** Fix race condition `LocationId` trong `AuctionGetOffers/RequestsResponseHandler`, gắn `CapturedAtUtc`/`ServerId`; đồng bộ hóa `TradeService` bằng `_marketCacheLock` + bộ đếm O(1) + lưu/nạp JSON cache cục bộ `market-orders-cache.json` (TTL 60p); nâng cấp `MarketArbitrageService` (thuế 6.5%/10.5%, TTL, server, search, onlyProfitable, `FreshnessText`, ưu tiên đủ 2 phía); fix `GameLauncherService` bỏ `MainModule` (chuẩn Compliance), dispose `Process` handles và poll nền.
  17. ✅ **Frontend & Dead Code:** `FlipProfitViewModel` + `FlipProfitView` chạy `Compute()` trên `Task.Run`, debounce nền bằng `Interlocked.Exchange` + `Dispose`, chỉ tính khi tab mở, sửa `AvgRoiPercent`/`BestNetProfitSilver`, tô màu lãi/lỗ (`ProfitBrushConverter`), hỗ trợ tìm kiếm & nút Refresh theo tab, thêm checkbox thuế/lọc lãi & cột Độ mới; `MainViewModel` dùng O(1) stats; sửa double emoji `🚀` Dashboard; đổi splash text `MainWindow` sang `"Starting AlbionPulse…"`; dọn ~500 dòng code chết PoW/Sharing trong `SettingsViewModel`.
  18. ✅ **Khóa Auto-Updater Upstream (lỗi nghiêm trọng phát hiện khi test runtime):** Ngăn `ClientUpdater` & `SettingsManager` tải bản gốc `JPCodeCraft/AlbionDataAvalonia` cài đè làm bật lại upload và crash DB migration.
  19. ✅ **Bộ Icon AlbionPulse mới & Xóa sạch 6 icon cũ:** Tạo `albionpulse.{png,ico,icns}` qua `scripts/generate_app_icons.ps1`, xóa sạch `afm-logo.*`, `albiondata-client.*`, `logo.ico`, `logo.icns`, nhúng `<ApplicationIcon>` vào `AFMDataClient.exe`, cập nhật toàn bộ cửa sổ/tray/installer/macOS và Desktop shortcut.
- **Đã hoàn thành Giai đoạn 8 (03/12/2026 — Fix Treo, Ngốn CPU & Single-Instance):**
  20. ✅ **Diệt ngốn 39.3% CPU & `Application Hang`:** Ràng `ProgressBar.IsIndeterminate="{Binding IsInitializing}"` ở `MainWindow.axaml` (và `LegendarySaleWindow`), tối ưu `GameLauncherService` bằng `CreateToolhelp32Snapshot`, `Uploader` dùng `SemaphoreSlim` (bỏ polling 100ms), `LaunchGame`/`ScanGame` chạy nền. UI thread khi chờ về `0.0ms`, tổng CPU hệ thống ~0.28%.
  21. ✅ **Fix crash mở đúp shortcut & vòng lặp Npcap:** Chuyển Named Mutex sang `Program.Main()` trước khi khởi tạo Avalonia kèm `EventWaitHandle` gọi cửa sổ đang chạy lên tiền cảnh (`ExitCode = 0`, 0 `startup-crash.txt`); sửa `IdleService` tôn trọng đủ chu kỳ 20 phút thay vì lặp restart Npcap mỗi 5 phút.
- **Đã hoàn thành Giai đoạn 9 (03/12/2026 — Chuẩn hóa BattlEye-Safe Launcher A + C):**
  22. ✅ **Zero Process Watcher:** Gỡ bỏ hoàn toàn quét tiến trình game (`CreateToolhelp32Snapshot` / `GetProcessesByName` / timer 3s) khỏi `GameLauncherService`, `App.axaml.cs`, `MainViewModel` và `DashboardView`. Trạng thái kết nối Hero Card chỉ đọc thụ động từ gói tin mạng (`PlayerState.IsInGame`).
  23. ✅ **Official `AlbionLauncher.exe` Only:** Tự động chuẩn hóa đường dẫn cũ (`game\Albion-Online.exe` → `launcher\AlbionLauncher.exe`) khi mở app, chặn mở thẳng file game bỏ qua BattlEye, và hiển thị cảnh báo BattlEye trong Settings nếu đường dẫn trỏ thẳng `Albion-Online.exe`.
- **Trạng thái build & runtime:** Solution build **0 Error**; 0 tiến trình daemon ẩn giữ Mutex — sẵn sàng để User nhấn đúp mở trực tiếp **`AlbionPulse & Game`** ngoài Desktop.

### B. Bối cảnh & Dự định Tiếp theo của User (Immediate User Intent & Next Actions)
1. **User mở lại app & kiểm thử với game:**
   - Mở trực tiếp **`AlbionPulse & Game`** ngoài Desktop: đường dẫn trong `UserSettings.json` sẽ tự động chuyển sang `C:\Program Files (x86)\AlbionOnline\launcher\AlbionLauncher.exe`.
   - **Lưu ý phía Windows cho lỗi `Disallowed Program [Virtual Machine]`:** Nếu mở trực tiếp `AlbionLauncher.exe` mà BattlEye vẫn báo `[Virtual Machine]`, cần tắt Hyper-V / Virtual Machine Platform / Windows Sandbox / `codex-windows-sandbox-service` trên Windows rồi khởi động lại máy (AlbionPulse hoàn toàn không tạo máy ảo và không can thiệp BattlEye).
   - **Ghi chú thêm từ log 10:09:** Server Asia có dấu hiệu gửi gói chợ mã hóa (`Encrypted packet received! You can't see market orders!`) — nếu tình trạng này tiếp diễn khi test chợ, cần kiểm tra nguyên nhân mã hóa gói tin phía game (không liên quan BattlEye).
2. **Lưu ý Compliance (BẮT BUỘC mọi phiên):** Tuyệt đối không inject/đọc bộ nhớ/quét tiến trình game, không bypass BattlEye, không auto-click/bot, không gửi packet, upload & auto-updater upstream luôn tắt.
3. **Kế hoạch phát triển tiếp theo khi User yêu cầu:**
   - Dọn bản `Albion Free Market Data Client v0.60.0.0` cũ còn trong `%LocalAppData%\Programs` / Start Menu nếu User muốn; đóng gói Release installer Inno Setup cho AlbionPulse hoặc phát triển thêm bộ lọc cho tab Quét chợ.

### C. Hướng dẫn Thao tác cho Agent Tiếp theo:
- **Biên dịch thử nghiệm:** `C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln`
- **Xử lý nếu bị file lock:** `powershell -Command "Stop-Process -Name AFMDataClient -Force -ErrorAction SilentlyContinue"`
- **Quy trình làm việc chuẩn:**
  1. Lắng nghe ý tưởng -> (2) Phân tích 3 phương án -> (3) Đợi user chốt -> (4) Lên Implementation Plan artifact mới -> (5) Đợi chốt plan -> (6) Code -> (7) Cập nhật `docs/features.md` & `docs/timeline.md` (bao gồm cập nhật mục bàn giao 6 này) -> (8) Lưu artifacts vào `docs/tasks/<YYYY-MM-DD>_<Feature>/` -> (9) Commit tiếng Việt & Push sau khi `git fetch`.
