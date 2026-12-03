# Danh sách Công việc — Chuẩn hóa Launcher Chính thức & Gỡ Bỏ Quét Tiến trình Game (Phương án A + C)

- [x] Gỡ bỏ toàn bộ Game Process Watcher & P/Invoke trong `GameLauncherService.cs`; chỉ dò và khởi chạy `AlbionLauncher.exe` chính thức kèm `NormalizeConfiguredLauncherPath()` và `IsDirectGameClientPath()`
- [x] Cập nhật `App.axaml.cs`: bỏ `StartProcessWatcher()` / `gameLauncher.Dispose()`, gọi `NormalizeConfiguredLauncherPath()` khi khởi động
- [x] Cập nhật `MainViewModel.cs` & `DashboardView.axaml`: bỏ nút Quét tiến trình & sự kiện watcher; gắn trạng thái Hero Card hoàn toàn vào `_playerState.IsInGame` (thụ động)
- [x] Cập nhật `SettingsViewModel.cs` & `SettingsView.axaml`: bỏ checkbox Auto-Connect Watcher, thêm cảnh báo BattlEye nếu trỏ trực tiếp vào `Albion-Online.exe` và mô tả chế độ thụ động
- [x] Cập nhật chuỗi đa ngôn ngữ `Strings.vi-VN.axaml` & `Strings.en-US.axaml`
- [x] Kiểm tra Compliance bằng grep (0 truy vấn tiến trình game, 0 Post/Put/Patch) & build `Debug` 0 Error
- [x] Cập nhật `docs/features.md`, `docs/timeline.md`, lưu artifacts vào `docs/tasks/2026-12-03_battleye_safe_launcher/` và commit/push Git
