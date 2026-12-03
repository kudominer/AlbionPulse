# Kế hoạch Triển khai — Chuẩn hóa Launcher Chính thức & Gỡ Bỏ Quét Tiến trình Game (Phương án A + C)

> **Phiên bản:** v1 (`implementation_plan_battleye_safe_launcher.md`)  
> **Phạm vi:** Kết hợp **Phương án A** (chuẩn hóa khởi chạy qua `AlbionLauncher.exe` chính thức + cảnh báo an toàn) và **Phương án C** (gỡ bỏ hoàn toàn bộ quét tiến trình game để tách biệt tuyệt đối với BattlEye Anti-Cheat).

---

## 🛡️ Cam kết Compliance & An toàn với BattlEye
- **Zero Process Interaction:** Gỡ bỏ 100% các lệnh liệt kê/truy vấn tiến trình game (`CreateToolhelp32Snapshot`, `Process.GetProcessesByName`, `Game Process Watcher` 3 giây) khỏi ứng dụng.
- **Chỉ khởi chạy Launcher chính thức:** Không bao giờ mở trực tiếp `game\Albion-Online.exe` bỏ qua `AlbionLauncher.exe` & `BEService`.
- **Không can thiệp / không bypass BattlEye:** Tuân thủ tuyệt đối [docs/compliance.md](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/docs/compliance.md); ứng dụng chỉ lắng nghe thụ động lưu lượng UDP port `5056` qua Npcap (`DeviceModes.None`).
- **Ghi chú phía Windows:** Lỗi `Reason: Disallowed Program [Virtual Machine]` do Windows bật Hypervisor (`HvHost` / Hyper-V / Virtual Machine Platform / Sandbox) vẫn cần tắt bằng tùy chọn chính thống trên Windows nếu máy bạn còn gặp khi mở trực tiếp `AlbionLauncher.exe`.

---

## 🧩 Chi tiết Thay đổi Theo File

### 1. [GameLauncherService.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Launcher/GameLauncherService.cs)
- **Gỡ bỏ hoàn toàn Process Watcher (Phương án C):**
  - Xóa timer 3 giây, `StartProcessWatcher()`, `StopProcessWatcher()`, `PollGameProcess()`, `CheckIsGameRunning()`, `CheckIsGameRunningWindowsSnapshot()`, `HasProcess()`, toàn bộ P/Invoke `kernel32.dll`, `IsGameRunning`, `GameRunningStateChanged`, `GameDetected`, và `IDisposable`.
- **Chuẩn hóa Official Launcher (Phương án A):**
  - Thêm `IsDirectGameClientPath(string? path)`: kiểm tra xem đường dẫn có trỏ trực tiếp tới `Albion-Online.exe` hoặc `Albion-Online_BE.exe` hay không.
  - Thêm `NormalizeConfiguredLauncherPath()`: nếu `UserSettings.GameExecutablePath` đang trỏ vào `...\game\Albion-Online.exe` (hoặc `Albion-Online_BE.exe`) và tìm thấy `launcher\AlbionLauncher.exe` ở thư mục cài đặt gốc → tự động cập nhật `UserSettings.GameExecutablePath` sang `...\launcher\AlbionLauncher.exe` (xử lý tự động file `UserSettings.json` hiện tại của người dùng).
  - Cập nhật `DetectGameExecutablePath()`: chỉ tìm **`launcher\AlbionLauncher.exe`** (Standalone tại `C:\Program Files (x86)\AlbionOnline\launcher\AlbionLauncher.exe`, `C:\Program Files\...`, `D:\...`, `E:\...`, và Steam `steamapps\common\Albion Online\launcher\AlbionLauncher.exe`).
  - Cập nhật `LaunchGame(out string message)`:
    - Không gọi bất kỳ kiểm tra tiến trình nào.
    - Tự gọi `NormalizeConfiguredLauncherPath()` trước khi khởi chạy.
    - Nếu đường dẫn vẫn là `Albion-Online.exe` trực tiếp mà không có `AlbionLauncher.exe` → **chặn mở thẳng** và trả thông báo hướng dẫn người dùng chọn đúng `AlbionLauncher.exe` trong Cài đặt.
    - Mở `AlbionLauncher.exe` bằng `ProcessStartInfo { FileName = exePath, WorkingDirectory = ..., UseShellExecute = true }`.
  - Giữ nguyên `CreateDesktopShortcut(out string message)`.

### 2. [App.axaml.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/App.axaml.cs)
- Gỡ bỏ lời gọi `gameLauncher.StartProcessWatcher();` khi khởi động và `gameLauncher.Dispose();` khi thoát.
- Gọi `gameLauncher.NormalizeConfiguredLauncherPath();` ngay sau khi nạp `SettingsManager` để tự động chỉnh lại cấu hình cũ trỏ nhầm vào `game\Albion-Online.exe`.

### 3. [MainViewModel.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/ViewModels/MainViewModel.cs) & [DashboardView.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Views/DashboardView.axaml)
- **MainViewModel.cs:**
  - Gỡ bỏ đăng ký sự kiện `GameRunningStateChanged`, gỡ bỏ `IsSearchingGame` và lệnh `ScanGameCommand`.
  - Đồng bộ `IsGameRunning` hoàn toàn theo trạng thái gói tin thụ động **`_playerState.IsInGame`** (cập nhật trong `UpdateState`) — **0 truy vấn tiến trình**.
  - Cập nhật `LaunchGame()`: chạy `Task.Run(() => _gameLauncherService.LaunchGame(out var msg))` và hiển thị thông báo kết quả (không poll tiến trình).
- **DashboardView.axaml:**
  - Gỡ bỏ nút 🔍 `ScanGameCommand` khỏi Gaming Launcher Hero Card.
  - Giữ lại đèn trạng thái kết nối mạng thụ động, nút **"🖥️ Tạo Shortcut"** và nút **"🚀 Mở Albion Launcher"** (tự động disable khi `_playerState.IsInGame == true`).

### 4. [SettingsViewModel.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/ViewModels/SettingsViewModel.cs) & [SettingsView.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Views/SettingsView.axaml)
- **SettingsViewModel.cs:**
  - Thêm thuộc tính `IsDirectGameExeWarningVisible` (tính từ `GameLauncherService.IsDirectGameClientPath(UserSettings.GameExecutablePath)`) và tự thông báo `OnPropertyChanged` khi `UserSettings.GameExecutablePath` thay đổi.
- **SettingsView.axaml:**
  - Gỡ bỏ checkbox `Launcher_AutoConnectSetting` (vì không còn quét tiến trình; sniffer luôn chạy thụ động độc lập).
  - Thêm dòng mô tả chế độ thụ động an toàn (`Launcher_PassiveModeDesc`) và khung cảnh báo màu vàng/đỏ hiển thị ngay khi `IsDirectGameExeWarningVisible == true` (`Launcher_BattlEyeWarning`).

### 5. [Strings.vi-VN.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Localization/Strings.vi-VN.axaml) & [Strings.en-US.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Localization/Strings.en-US.axaml)
- Cập nhật các khóa song ngữ:
  - `Launcher_PlayGame`: `"🚀 Mở Albion Launcher"` / `"🚀 Open Albion Launcher"`
  - `Launcher_GamePath`: `"Đường dẫn Albion Launcher (AlbionLauncher.exe)"` / `"Albion Launcher Path (AlbionLauncher.exe)"`
  - `Launcher_GamePathWatermark`: `"Ví dụ: C:\\Program Files (x86)\\AlbionOnline\\launcher\\AlbionLauncher.exe"`
  - `Launcher_GameRunning`: `"Đã kết nối với Albion Online"` / `"Connected to Albion Online"`
  - `Launcher_GameStopped`: `"Đang chờ dữ liệu từ Albion Online"` / `"Waiting for Albion Online traffic"`
  - Thêm `Launcher_PassiveModeDesc` và `Launcher_BattlEyeWarning`.

---

## ✅ Kiểm chứng & Bàn giao
1. **Kiểm tra Compliance bằng grep:**
   - **0** lời gọi `GetProcessesByName`, `CreateToolhelp32Snapshot`, `Process32First`, `MainModule` (trên tiến trình ngoài) trong `AlbionDataAvalonia/Launcher/`.
   - **0** lời gọi `PostAsync`/`PutAsync`/`PatchAsync` trong `AlbionDataAvalonia/Network/`.
2. **Build kiểm tra:** Tắt `AFMDataClient.exe` nếu đang mở, chạy `C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln` đảm bảo **0 Error** và **0 warning mới**.
3. **Không khởi chạy daemon ẩn chiếm Mutex:** Sau khi build xong, giữ sạch 0 tiến trình ẩn để bạn mở trực tiếp bằng icon **`AlbionPulse & Game`** ngoài Desktop (đồng thời kiểm tra file `UserSettings.json` được tự động chuyển sang `AlbionLauncher.exe`).
4. **Tài liệu & Git:** Cập nhật `docs/features.md`, `docs/timeline.md`, lưu bộ 3 artifacts vào `docs/tasks/2026-12-03_battleye_safe_launcher/`, commit tiếng Việt (không `Co-Authored-By`), `git fetch` và `git push`.
