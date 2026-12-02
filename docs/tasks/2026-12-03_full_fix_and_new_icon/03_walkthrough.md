# Báo cáo Nghiệm thu — Khắc phục Toàn diện & Bộ Icon AlbionPulse Mới (Phương án B)

> **Ngày hoàn thành:** 2026-12-03  
> **Kết quả build:** `0 Error(s)` (giảm cảnh báo từ 111 xuống 99; 0 cảnh báo mới ở các file sửa đổi)  
> **Tuân thủ Compliance:** 0 lời gọi `PostAsync`/`PutAsync`/`PatchAsync` trong `Network/`; đã gỡ hoàn toàn truy cập `process.MainModule` vào game; đã khóa hoàn toàn auto-updater upstream.

---

## 1. Các Lỗi Đã Khắc Phục (Data / Backend / Compliance)

| Hạng mục | Nguyên nhân gốc | Cách khắc phục | File chính |
|---|---|---|---|
| **Race condition gán `LocationId` lệnh chợ** | Handler gọi `AddMarketOrdersToCache()` (bắn event refresh ngay) **trước** khi gán `LocationId = playerState.Location.Id` | Gán `LocationId`, `CapturedAtUtc`, `ServerId` đầy đủ trước khi đưa vào cache | [AuctionGetOffersResponseHandler.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Network/Responses/Handlers/AuctionGetOffersResponseHandler.cs), [AuctionGetRequestsResponseHandler.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Network/Responses/Handlers/AuctionGetRequestsResponseHandler.cs), [MarketOrder.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Network/Models/MarketOrder.cs) |
| **Crash/hỏng queue đa luồng & mất cache chợ khi tắt app** | `orderInsertionOrder` (`Queue<ulong>`) không thread-safe khi nhiều packet đến đồng thời; cache chỉ nằm trên RAM và Dashboard quét lại 20.000 phần tử mỗi lần cập nhật | Bọc đồng bộ `_marketCacheLock`, bộ đếm O(1) `GetMarketOrderStats()`, lọc TTL 60 phút + `ServerId`, lưu/nạp JSON nguyên tử tại `%LocalAppData%\AFMDataClient\data\market-orders-cache.json` (auto-save 15s + flush khi thoát) | [TradeService.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Network/Services/TradeService.cs), [App.axaml.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/App.axaml.cs) |
| **Rò rỉ Process handle & rủi ro Compliance (BattlEye)** | `GameLauncherService` poll `Process.GetProcessesByName` trên UI thread mỗi 3s không `Dispose()`, và đọc `process.MainModule` trên `Albion-Online` / `Albion-Online_BE` | Gỡ hoàn toàn `TryCapturePathFromProcess` (`MainModule`), `Dispose()` mọi đối tượng `Process`, chuyển sang `System.Threading.Timer` nền + `IDisposable` | [GameLauncherService.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Launcher/GameLauncherService.cs) |
| **Lỗi chí mạng Auto-Updater Upstream (phát hiện khi test runtime)** | `DefaultAppSettings.json` và `SettingsManager.cs` vẫn trỏ về `JPCodeCraft/AlbionDataAvalonia`; 6 giây sau khi mở app nó tự tải bản gốc `v0.60.0.0` cài đè (vừa bật lại upload trái Compliance, vừa kill AlbionPulse rồi crash do lệch migration `AddCombatAndLootPersistence`) | Xóa `LatestVersionUrl` / `LatesVersionDownloadUrl` upstream, khóa tải `DefaultAppSettings.json` từ CDN upstream, chỉ kích hoạt `_updateTimer` khi có URL fork riêng; đồng bộ `UploadSpecsToAfm: false` trong `DefaultUserSettings.json` | [DefaultAppSettings.json](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/DefaultAppSettings.json), [DefaultUserSettings.json](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/DefaultUserSettings.json), [SettingsManager.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Settings/SettingsManager.cs), [App.axaml.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/App.axaml.cs), [ClientUpdater.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/ClientUpdater.cs) |

---

## 2. Cải tiến Frontend, ViewModels & Dọn Code Chết

- **Chống đơ UI & rò rỉ CTS ([FlipProfitViewModel.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/ViewModels/FlipProfitViewModel.cs), [MainViewModel.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/ViewModels/MainViewModel.cs)):**
  - Offload `MarketArbitrageService.Compute(...)` sang `Task.Run(...)`.
  - Debounce 250ms chạy hoàn toàn trên ThreadPool với `Interlocked.Exchange` + `Dispose()` cho `CancellationTokenSource`; chỉ tính scanner khi tab Quét chợ đang mở (`_isScannerTabActive`).
  - Dashboard đọc bộ đếm O(1) `_tradeService.GetMarketOrderStats()`.
- **Logic & UX Quét chợ ([MarketArbitrageService.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Network/Services/MarketArbitrageService.cs), [FlipProfitView.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Views/FlipProfitView.axaml), [ProfitBrushConverter.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Converters/ProfitBrushConverter.cs)):**
  - Giữ ưu tiên sắp xếp nhóm đủ 2 phía (`HasBothSides`) trước nhóm 1 phía; tính `BestNetProfitSilver` và `AvgRoiPercent` chỉ trên nhóm đủ 2 phía.
  - Tô màu xanh/đỏ/xám cho lãi/lỗ/thiếu giá ở cả Closed Flips và Quét chợ.
  - Bổ sung chọn thuế **Premium (6.5%) / Non-Premium (10.5%)**, checkbox **Chỉ hiện có lãi**, lọc **Tìm kiếm** (debounce 150ms), cột **Độ mới** (`FreshnessText`), và nút **Làm mới** hoạt động đúng theo tab đang mở.
- **Sửa lỗi UI nhỏ & Dọn code chết:**
  - Fix trùng emoji tên lửa (`🚀 🚀`) trên nút Play ở [DashboardView.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Views/DashboardView.axaml).
  - Đổi text khởi động `"Starting Albion Data Client…"` → `"Starting AlbionPulse…"` ở [MainWindow.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Views/MainWindow.axaml).
  - Bổ sung key đa ngôn ngữ vi/en ở [Strings.vi-VN.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Localization/Strings.vi-VN.axaml) & [Strings.en-US.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Localization/Strings.en-US.axaml).
  - Dọn hơn **500 dòng code chết** PoW & Private Sharing không còn dùng trong [SettingsViewModel.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/ViewModels/SettingsViewModel.cs).

---

## 3. Bộ Icon AlbionPulse Mới & Xóa Sạch Icon Cũ

- Sinh bộ icon mới từ thiết kế logo khiên vàng + sóng nhịp xanh ngọc trên nền Slate tối bằng [scripts/generate_app_icons.ps1](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/scripts/generate_app_icons.ps1):
  - `AlbionDataAvalonia/Assets/albionpulse.png` (512×512 RGBA bo góc trong suốt mịn)
  - `AlbionDataAvalonia/Assets/albionpulse.ico` (multi-size embedded PNG: 16, 24, 32, 48, 64, 128, 256px)
  - `AlbionDataAvalonia/Assets/albionpulse.icns` (macOS iconset container 16–512px)
- **Đã xóa sạch 6 file icon cũ:** `afm-logo.ico`, `afm-logo.png`, `albiondata-client.ico`, `albiondata-client.png`, `logo.ico`, `logo.icns` (giữ nguyên `Assets/Icons/icon_shop_premium.png`).
- **Đã cập nhật 100% tham chiếu:** `App.axaml` (TrayIcon), `MainWindow.axaml`, 8 cửa sổ dialog, `GatheringViewModel.cs` (Share Card), `AlbionDataAvalonia.csproj`, `<ApplicationIcon>` trong `AlbionDataAvalonia.Desktop.csproj`, `inno.iss`, macOS `Info.plist`/`.csproj`, và shortcut ngoài Desktop (`AlbionPulse & Game.lnk`).

---

## 4. Kết quả Kiểm chứng

- `Select-String` kiểm tra toàn repo: **0 tham chiếu icon cũ**, **0 HTTP Post/Put/Patch** trong `Network/`.
- `dotnet build -c Debug AlbionDataAvalonia.sln`: **0 Error(s)**.
- Khởi chạy thực tế `AFMDataClient.exe`:
  - `Startup initialization completed in ~2.3s`
  - Mở đầy đủ adapter mạng với filter `udp port 5056` (`Listening to Albion network packages!`)
  - Không còn kích hoạt auto-updater upstream, không xuất hiện `startup-crash.txt`, ứng dụng chạy ổn định.
- *Ghi chú NuGet:* Cảnh báo `NU1608` (`Microsoft.CodeAnalysis.Workspaces.MSBuild 5.0.0` vs `5.3.0`) đến từ gói upstream EF Core Design vs Roslyn; giữ nguyên phiên bản gói để không phá vỡ tương thích build.
