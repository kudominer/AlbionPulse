# Danh sách Công việc — Khắc phục Toàn diện & Tạo Bộ Icon AlbionPulse Mới (Phương án B)

## 1. Tầng Data & Backend
- [x] Thêm `CapturedAtUtc` và `ServerId` vào `MarketOrder.cs`
- [x] Fix race condition gán `LocationId`, `CapturedAtUtc`, `ServerId` trước khi cache trong `AuctionGetOffersResponseHandler.cs` & `AuctionGetRequestsResponseHandler.cs`
- [x] Fix thread-safety (`_marketCacheLock`), bộ đếm O(1) `GetMarketOrderStats()`, lọc TTL/Server và lưu/nạp JSON cache cục bộ (`market-orders-cache.json`) trong `TradeService.cs`
- [x] Nâng cấp `ArbitrageOpportunity.cs` & `MarketArbitrageService.cs` (thuế Premium/Non-Premium, TTL, ServerId, SearchText, OnlyProfitable, `FreshnessText`, ưu tiên sort đủ 2 phía)
- [x] Fix `GameLauncherService.cs` (bỏ `process.MainModule` chuẩn Compliance, `Dispose()` Process handles, chuyển poll sang nền, `IDisposable`)
- [x] Vá lỗi chí mạng phát hiện khi test runtime: khóa Auto-Updater upstream `JPCodeCraft/AlbionDataAvalonia` (`DefaultAppSettings.json`, `SettingsManager.cs`, `App.axaml.cs`, `ClientUpdater.cs`) và đồng bộ `DefaultUserSettings.json` (`UploadSpecsToAfm = false`)

## 2. Tầng Frontend, ViewModels & Dọn Code Chết
- [x] Tạo `ProfitBrushConverter.cs` tô màu xanh/đỏ/xám cho lãi/lỗ
- [x] Nâng cấp `FlipProfitViewModel.cs` (`Task.Run`, debounce background `Interlocked.Exchange` + `Dispose`, chỉ tính khi tab mở, sửa `AvgRoiPercent`/`BestNetProfitSilver`/sort, thêm Premium tax & OnlyProfitable & SearchText & Refresh đúng tab, `IDisposable`)
- [x] Cập nhật `FlipProfitView.axaml` (màu lãi/lỗ, cột Độ mới, checkbox Premium & Chỉ hiện có lãi, nút Refresh đúng tab)
- [x] Tối ưu `MainViewModel.cs` (debounce background + `GetMarketOrderStats()` O(1)), fix double emoji `DashboardView.axaml`, đổi splash text `MainWindow.axaml`, cập nhật `Strings.vi-VN.axaml` & `Strings.en-US.axaml`
- [x] Dọn sạch code chết Vòng 2 trong `SettingsViewModel.cs`, cập nhật `UserSettings.cs` & `App.axaml.cs` (nạp/lưu cache chợ & dispose khi thoát)

## 3. Tạo Bộ Icon AlbionPulse Mới & Xóa Icon Cũ
- [x] Tạo logo gốc AlbionPulse bằng `image-generator`
- [x] Tạo script `scripts/generate_app_icons.ps1` xuất `albionpulse.png`, `albionpulse.ico` (multi-size), `albionpulse.icns` với bo góc trong suốt mịn
- [x] Xóa sạch 6 file icon cũ (`afm-logo.*`, `albiondata-client.*`, `logo.ico`, `logo.icns`)
- [x] Cập nhật toàn bộ tham chiếu icon (`App.axaml`, `MainWindow.axaml`, 8 dialog windows, `GatheringViewModel.cs`, `.csproj`, `<ApplicationIcon>`, `inno.iss`, macOS `Info.plist`/`.csproj`) và Desktop shortcut

## 4. Kiểm chứng, Khởi chạy, Tài liệu & Git
- [x] Kiểm tra sạch 0 tham chiếu icon cũ & tuân thủ Compliance (0 Post/Put/Patch)
- [x] Build solution `Debug` đạt 0 Error
- [x] Khởi chạy `AFMDataClient.exe` và xác minh chạy ổn định không crash, lắng nghe UDP port 5056
- [x] Cập nhật `docs/features.md` & `docs/timeline.md`
- [x] Lưu artifacts vào `docs/tasks/2026-12-03_full_fix_and_new_icon/` (`01_plan.md`, `02_task.md`, `03_walkthrough.md`)
- [x] Git commit tiếng Việt & `git fetch` + `git push`
