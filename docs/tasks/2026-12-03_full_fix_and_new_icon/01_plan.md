# Kế hoạch Triển khai — Khắc phục Toàn diện Data/Backend/Frontend & Tạo Bộ Icon AlbionPulse Mới (Phương án B)

> **Phiên bản:** v1 (`implementation_plan_full_fix_and_icon.md`)  
> **Phạm vi:** Phương án B đã được chủ dự án chốt — Sửa dứt điểm toàn bộ lỗi đa luồng, hiệu năng UI, logic & UX Quét chợ, bổ sung lưu bền vững cache chợ cục bộ (JSON, không cần EF migration), tăng cường Compliance, dọn code chết Vòng 2, thay thế hoàn toàn bộ icon ứng dụng mới & xóa sạch 6 file icon cũ, sau đó build kiểm chứng và khởi chạy ứng dụng.

---

## 🛡️ Cam kết Compliance & An toàn Tài khoản
- **Không** bật lại bất kỳ upload nào (`Post`/`Put`/`Patch`); giữ nguyên toàn bộ rào chặn tại `AFMUploader.cs` & `Uploader.cs`.
- **Tăng cường Compliance:** Gỡ bỏ hoàn toàn việc gọi `process.MainModule?.FileName` trên tiến trình game (`Albion-Online` / `Albion-Online_BE`) trong `GameLauncherService.cs` để không mở handle đọc module của tiến trình được bảo vệ bởi BattlEye.
- **Không** tạo/sửa EF Core migration (tuân thủ `AGENTS.md`); cache chợ bền vững được lưu dạng file JSON cục bộ tại `%LocalAppData%\AFMDataClient\data\market-orders-cache.json`.

---

## 🧩 Phần 1 — Sửa lỗi Tầng Data & Backend

### 1.1. Bổ sung metadata thời gian & server cho `MarketOrder`
- **File:** [MarketOrder.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Network/Models/MarketOrder.cs)
- **Thay đổi:**
  - Thêm `public DateTime CapturedAtUtc { get; set; } = DateTime.UtcNow;` để phục vụ lọc TTL và hiển thị độ mới của giá.
  - Thêm `public int? ServerId { get; set; }` để tách biệt dữ liệu giữa các server (Asia / Americas / Europe).

### 1.2. Fix race condition gán `LocationId` trước khi đưa vào cache
- **Files:**
  - [AuctionGetOffersResponseHandler.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Network/Responses/Handlers/AuctionGetOffersResponseHandler.cs)
  - [AuctionGetRequestsResponseHandler.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Network/Responses/Handlers/AuctionGetRequestsResponseHandler.cs)
- **Thay đổi:**
  - Đưa vòng lặp gán `LocationId`, `CapturedAtUtc = DateTime.UtcNow`, và `ServerId = playerState.AlbionServer?.Id` lên **trước** lời gọi `tradeService.AddMarketOrdersToCache(value.marketOrders)`.
  - Đảm bảo mọi subscriber của `OnMarketOrdersChanged` luôn đọc được `MarketOrder` đã đầy đủ thông tin vị trí/server/thời gian.

### 1.3. Fix Thread-Safety, Bộ đếm O(1), TTL & Lưu Cache Bền vững trong `TradeService`
- **File:** [TradeService.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Network/Services/TradeService.cs)
- **Thay đổi:**
  - Dùng khóa riêng `private readonly object _marketCacheLock = new();` đồng bộ mọi thao tác đọc/ghi/evict trên `marketOrdersCache` (chuyển sang `Dictionary<ulong, MarketOrder>` bên trong lock cho gọn và nhất quán 100%) cùng `orderInsertionOrder` (`Queue<ulong>`). Loại bỏ triệt để nguy cơ hỏng queue/crash khi burst gói tin đa luồng.
  - Duy trì bộ đếm O(1) (`_cachedOfferCount`, `_cachedRequestCount`) và cung cấp `GetMarketOrderStats()` trả `(int Offers, int Requests, int Total)` không cần copy/duyệt 20.000 phần tử mỗi lần Dashboard cập nhật.
  - Mở rộng `GetMarketOrdersSnapshot(TimeSpan? maxAge = null, int? serverId = null)` tự lọc các lệnh quá hạn TTL (mặc định 60 phút) và khác server hiện tại.
  - **Lưu bền vững (Phương án B):**
    - Lưu file tại `Path.Combine(AppData.DataDirectoryPath, "market-orders-cache.json")`.
    - `LoadMarketOrdersCacheAsync()`: nạp lại các order còn trong hạn TTL khi app khởi động, cập nhật bộ đếm và phát `OnMarketOrdersChanged`.
    - Auto-save có debounce 15 giây (dùng `System.Threading.Timer` nền, không block UI) mỗi khi có dữ liệu mới + `SaveMarketOrdersCache()` ghi nguyên tử (`*.tmp` → `File.Move(..., overwrite: true)`) khi đóng ứng dụng.
  - Xóa field chết `private List<Trade> Trades` không sử dụng.

### 1.4. Nâng cấp `MarketArbitrageService` & `ArbitrageOpportunity`
- **Files:**
  - [ArbitrageOpportunity.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Network/Models/ArbitrageOpportunity.cs)
  - [MarketArbitrageService.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Network/Services/MarketArbitrageService.cs)
- **Thay đổi:**
  - Bổ sung vào `ArbitrageOpportunity`:
    - `DateTime LastUpdatedUtc` (mốc cập nhật mới nhất của 2 phía) & `string FreshnessText` (VD: `"Vừa xong"`, `"3p trước"`).
    - `bool HasBothSides => BuyUnitSilver > 0 && SellUnitSilver > 0;`
    - `bool IsProfitable => HasBothSides && NetProfitSilver > 0;`
  - Mở rộng `Compute(...)` nhận thêm:
    - `bool usePremiumTax = true` (`0.065` Premium / `0.105` Non-Premium),
    - `int? serverId = null`,
    - `TimeSpan? maxAge = null` (mặc định 60 phút),
    - `string? searchText = null` (lọc theo tên hiển thị hoặc `ItemId`),
    - `bool onlyProfitable = false`.
  - Hỗ trợ sắp xếp ngay trong `Compute` hoặc helper thống nhất, luôn xếp nhóm `HasBothSides == true` trước nhóm thiếu 1 phía (để món 1 phía có `NetProfit = 0` không nhảy lên trên món 2 phía bị lỗ).

### 1.5. Fix rò rỉ Process Handle, UI-Thread Blocking & Compliance ở `GameLauncherService`
- **File:** [GameLauncherService.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Launcher/GameLauncherService.cs)
- **Thay đổi:**
  - **Gỡ bỏ hoàn toàn `TryCapturePathFromProcess` (`process.MainModule`)** để tuyệt đối không truy vấn/mở handle vào tiến trình game (`Albion-Online` / `Albion-Online_BE`).
  - Trong `CheckIsGameRunning()`: luôn `Dispose()` mọi đối tượng `Process` trong mảng trả về từ `Process.GetProcessesByName(...)`.
  - Chuyển việc poll tiến trình mỗi 3 giây sang `System.Threading.Timer` nền (có cờ chống chồng lệnh `Interlocked.Exchange`), chỉ `Dispatcher.UIThread.Post` khi trạng thái chạy game thực sự thay đổi.
  - Implement `IDisposable` giải phóng timer sạch khi đóng app.

---

## 🎨 Phần 2 — Sửa lỗi Frontend, ViewModels & Dọn Code Chết

### 2.1. Thêm Converter màu Lãi / Lỗ
- **File mới:** `AlbionDataAvalonia/Converters/ProfitBrushConverter.cs`
- Trả màu xanh lá (`#10B981`) khi giá trị `> 0`, đỏ (`#EF4444`) khi `< 0`, xám (`#A1A1AA`) khi `== 0`.

### 2.2. Tối ưu triệt để `FlipProfitViewModel` & `FlipProfitView`
- **Files:**
  - [FlipProfitViewModel.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/ViewModels/FlipProfitViewModel.cs)
  - [FlipProfitView.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Views/FlipProfitView.axaml)
- **Thay đổi ViewModel:**
  - Tách cờ loading riêng (`IsScannerLoading`) hoặc tránh khóa chéo giữa tab Flips và tab Scanner; thực thi `_marketArbitrageService.Compute(...)` trong `Task.Run(...)` trên background thread rồi mới cập nhật `Opportunities` trên UI thread.
  - Sửa debounce trong `OnMarketOrdersChanged()`: dùng `Interlocked.Exchange` + `Dispose()` CTS cũ, thực hiện `Task.Delay(250, token)` ngay trên ThreadPool (không spam `Dispatcher.UIThread.Post` mỗi batch packet) và chỉ chạy khi `IsScannerTabSelected == true` (nếu đang ở tab khác thì đánh dấu `_scannerDirty = true` để tự tính ngay khi user mở tab Quét chợ).
  - Sửa `AvgRoiPercent` và `BestNetProfitSilver`: chỉ tính trên tập item `HasBothSides == true` để không bị kéo lệch bởi item thiếu 1 phía (`RoiPercent = 0`).
  - Sửa thứ tự sort theo `SelectedSortMode`: luôn giữ `OrderByDescending(o => o.HasBothSides)` làm tiêu chí ưu tiên số 1, sau đó mới tới `NetProfitSilver` hoặc `RoiPercent`.
  - Thêm thuộc tính gắn cài đặt: `UsePremiumTax` (mặc định theo `UserSettings.FlipScannerUsePremiumTax` hoặc tự đồng bộ với `PlayerState.HasPremium`), `OnlyProfitableScanner` (`UserSettings.FlipScannerOnlyProfitable`).
  - Kết nối `SearchText` lọc cả tab Quét chợ (có debounce 150ms cho gõ mượt) và thêm `RefreshActiveTabCommand` cho nút Refresh trên header (refresh đúng tab đang mở).
  - Implement `IDisposable` hủy đăng ký event (`AlbionLocations.LocationsReady`, `_tradeService.OnTradeAdded`, `_tradeService.OnMarketOrdersChanged`) và hủy/dispose CTS.
- **Thay đổi View ([FlipProfitView.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Views/FlipProfitView.axaml)):**
  - Áp dụng `ProfitBrushConverter` cho cột `NetProfitSilver` ở cả bảng *Closed Flips* và bảng *Quét chợ* (lỗ hiển thị màu đỏ, lãi xanh, thiếu giá màu xám).
  - Đổi nút Refresh trên header sang `RefreshActiveTabCommand`.
  - Trên thanh filter của tab Quét chợ: thêm 2 checkbox gọn **Thuế Premium (6.5%)** và **Chỉ hiện có lãi**.
  - Thêm cột nhỏ **Độ mới** (`FreshnessText`, width ~75px) vào bảng Quét chợ.

### 2.3. Tối ưu `MainViewModel`, `DashboardView`, `MainWindow` & Localization
- **Files:**
  - [MainViewModel.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/ViewModels/MainViewModel.cs)
  - [DashboardView.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Views/DashboardView.axaml)
  - [MainWindow.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Views/MainWindow.axaml)
  - [Strings.vi-VN.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Localization/Strings.vi-VN.axaml) & [Strings.en-US.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Localization/Strings.en-US.axaml)
- **Thay đổi:**
  - `MainViewModel`: sửa `OnMarketOrdersChangedForStats` dùng debounce background an toàn (`Interlocked.Exchange` + `Dispose()`) và gọi `_tradeService.GetMarketOrderStats()` O(1) thay vì quét lại toàn bộ 20.000 phần tử trên UI thread.
  - `DashboardView.axaml`: sửa lỗi trùng emoji `🚀` trên nút "Khởi chạy Albion Online" (bỏ `<TextBlock Text="🚀" />` dư vì chuỗi `Launcher_PlayGame` đã có sẵn `🚀`).
  - `MainWindow.axaml`: đổi text màn hình splash `"Starting Albion Data Client…"` → `"Starting AlbionPulse…"`.
  - Bổ sung đủ chuỗi `vi-VN` & `en-US` cho: `Flip_PremiumTaxToggle`, `Flip_OnlyProfitableToggle`, `Flip_FreshnessCol`.

### 2.4. Dọn Code Chết Vòng 2 trong `SettingsViewModel` & Cập nhật `UserSettings` / `App.axaml.cs`
- **Files:**
  - [SettingsViewModel.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/ViewModels/SettingsViewModel.cs)
  - [UserSettings.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Settings/UserSettings.cs)
  - [App.axaml.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/App.axaml.cs)
- **Thay đổi:**
  - Gỡ sạch toàn bộ code chết PoW & Private Sharing không còn giao diện tham chiếu trong `SettingsViewModel.cs` (giữ nguyên toàn bộ tab General, Combat, Gathering, Loot, Awakened, Backup).
  - Thêm vào `UserSettings.cs`: `FlipScannerUsePremiumTax = true`, `FlipScannerOnlyProfitable = false` (giữ nguyên các property cũ trong `UserSettings.cs` để không lỗi deserialize file `UserSettings.json` đang có trên máy người dùng).
  - Trong `App.axaml.cs`:
    - Gọi `tradeService.LoadMarketOrdersCacheAsync()` trong khối khởi động song song (`Task.WhenAll(...)`) để phục hồi dữ liệu quét chợ ngay khi mở app.
    - Trong `desktop.Exit`: gọi `tradeService.SaveMarketOrdersCache()`, `gameLauncher.Dispose()`, và dispose các ViewModel/timer sạch sẽ.

---

## 🖼️ Phần 3 — Tạo Bộ Icon AlbionPulse Mới & Xóa Sạch Icon Cũ

### 3.1. Tạo thiết kế Icon mới
- Dùng công cụ tạo ảnh (`image-generator`) thiết kế logo **AlbionPulse** hiện đại: biểu tượng khiên/đồng xu vàng ánh kim kết hợp nhịp sóng pulse xanh ngọc lục bảo trên nền tối Slate (`#18181B` / `#F59E0B` / `#10B981`), độ tương phản cao, rõ nét ở kích thước nhỏ 16×16 (khay hệ thống).
- Tạo script tiện ích tại `scripts/generate_app_icons.py` (đúng quy tắc không để script ở root) chuyển đổi ảnh gốc sang đầy đủ định dạng chuẩn:
  - `AlbionDataAvalonia/Assets/albionpulse.png` (512×512 PNG trong suốt/bo góc, dùng cho Share Card & Linux)
  - `AlbionDataAvalonia/Assets/albionpulse.ico` (multi-size PNG-in-ICO: 16, 24, 32, 48, 64, 128, 256px)
  - `AlbionDataAvalonia/Assets/albionpulse.icns` (chuẩn Apple ICNS chứa PNG các cỡ 16–512px)

### 3.2. Xóa sạch 6 file icon cũ
- Xóa các file sau khỏi `AlbionDataAvalonia/Assets/`:
  1. `afm-logo.ico`
  2. `afm-logo.png`
  3. `albiondata-client.ico`
  4. `albiondata-client.png`
  5. `logo.ico`
  6. `logo.icns`
- *(Giữ nguyên `Assets/Icons/icon_shop_premium.png` vì đây là biểu tượng trạng thái Premium trong game, không phải app icon).*

### 3.3. Cập nhật 100% tham chiếu Icon trong toàn dự án
- [App.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/App.axaml): `<TrayIcon Icon="/Assets/albionpulse.ico" ... />`
- [MainWindow.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Views/MainWindow.axaml) và **8 cửa sổ dialog** (`ConfirmClearLootWindow.axaml`, `ConfirmDeleteGatheringSessionWindow.axaml`, `ConfirmDiscardGatheringSessionWindow.axaml`, `ConfirmSaveGatheringSessionWindow.axaml`, `CsvExportOptionsWindow.axaml`, `GatheringSessionShareWindow.axaml`, `LegendarySaleWindow.axaml`, `UpdateAvailableWindow.axaml`): đổi `Icon="/Assets/logo.ico"` → `Icon="/Assets/albionpulse.ico"`.
- [GatheringViewModel.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/ViewModels/GatheringViewModel.cs): đổi `avares://AlbionDataAvalonia/Assets/afm-logo.png` → `avares://AlbionDataAvalonia/Assets/albionpulse.png`.
- [AlbionDataAvalonia.csproj](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/AlbionDataAvalonia.csproj): cập nhật `Assets\afm-logo.ico` → `Assets\albionpulse.ico` (`CopyToOutputDirectory=PreserveNewest`).
- [AlbionDataAvalonia.Desktop.csproj](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia.Desktop/AlbionDataAvalonia.Desktop.csproj): thêm `<ApplicationIcon>..\AlbionDataAvalonia\Assets\albionpulse.ico</ApplicationIcon>` để nhúng trực tiếp icon mới vào `AFMDataClient.exe` (hiển thị đúng trên Explorer, Taskbar và Desktop Shortcut).
- [inno.iss](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia.Desktop/pkg/inno.iss): đổi `Assets\afm-logo.ico` → `Assets\albionpulse.ico` (không thay đổi số version).
- [AlbionDataAvalonia.Desktop.MacOS.csproj](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia.Desktop.MacOS/AlbionDataAvalonia.Desktop.MacOS.csproj) & [Info.plist](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia.Desktop.MacOS/Info.plist): đổi `logo.icns` → `albionpulse.icns`.
- Nếu ngoài Desktop hiện có shortcut `AlbionPulse & Game.lnk`, tái tạo/cập nhật shortcut để nhận icon mới ngay lập tức.

---

## ✅ Phần 4 — Kiểm chứng, Khởi chạy, Tài liệu & Git

1. **Rà soát cảnh báo NuGet:** Kiểm tra cảnh báo `Microsoft.CodeAnalysis.Workspaces.Common` khi restore/build (đồng bộ tham chiếu nếu an toàn, không nâng cấp phiên bản phá vỡ tương thích).
2. **Build & Kiểm tra sạch tham chiếu:**
   - Tắt tiến trình `AFMDataClient` cũ (nếu đang chạy) tránh file-lock.
   - Grep xác nhận **0 tham chiếu** tới `afm-logo`, `albiondata-client`, `logo.ico`, `logo.icns` trong code/XAML/csproj và **0 HTTP Post/Put** trong `Network/`.
   - Chạy `C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln` đảm bảo **0 Error**.
3. **Khởi chạy & Xác minh Runtime:**
   - Khởi chạy `AlbionDataAvalonia.Desktop\bin\Debug\net10.0-windows\win-x64\AFMDataClient.exe`.
   - Kiểm tra sau 5 giây: tiến trình đang chạy ổn định, có cửa sổ hiển thị, không tạo file `startup-crash.txt`, log mới nhất không có lỗi fatal/exception.
4. **Cập nhật tài liệu & Lưu trữ Artifact:**
   - Cập nhật [docs/features.md](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/docs/features.md) và [docs/timeline.md](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/docs/timeline.md) (bao gồm mục bàn giao Agent mới nhất).
   - Sao chép artifacts sang `docs/tasks/<YYYY-MM-DD>_full_fix_and_new_icon/` (`01_plan.md`, `02_task.md`, `03_walkthrough.md`).
5. **Git Commit & Push:**
   - Commit tiếng Việt (không thêm `Co-Authored-By`).
   - Thực hiện `git fetch` kiểm tra `origin/master` trước khi `git push` (dừng lại hỏi nếu phát hiện conflict).
