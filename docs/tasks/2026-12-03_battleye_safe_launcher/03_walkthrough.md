# Báo cáo Nghiệm thu — Chuẩn hóa Launcher Chính thức & Gỡ Bỏ Quét Tiến trình Game (Phương án A + C)

> **Ngày hoàn thành:** 2026-12-03  
> **Kết quả build:** `0 Error(s)`  
> **Kiểm tra Compliance:** **0** lệnh liệt kê/mở handle tiến trình trong `Launcher/`; **0** lời gọi `PostAsync`/`PutAsync`/`PatchAsync` trong `Network/`.

---

## 1. Tóm tắt Thay đổi Đã Thực hiện

- **[GameLauncherService.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Launcher/GameLauncherService.cs):**
  - Gỡ bỏ hoàn toàn bộ quét tiến trình (`StartProcessWatcher`, `StopProcessWatcher`, `CheckIsGameRunning`, `CreateToolhelp32Snapshot`, `Process.GetProcessesByName`, timer 3 giây, `IDisposable`).
  - Chuẩn hóa `DetectGameExecutablePath()` chỉ tìm **`launcher\AlbionLauncher.exe`** (Standalone và Steam).
  - Thêm `IsDirectGameClientPath()` và `NormalizeConfiguredLauncherPath()` tự động chuyển đường dẫn `UserSettings.json` cũ (`...\game\Albion-Online.exe` hoặc `Albion-Online_BE.exe`) sang `...\launcher\AlbionLauncher.exe`.
  - Chặn mở trực tiếp `Albion-Online.exe` trong `LaunchGame()` nếu không có launcher chính thức đi kèm để tránh bị BattlEye từ chối.
- **[App.axaml.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/App.axaml.cs):**
  - Xóa `gameLauncher.StartProcessWatcher()` và `gameLauncher.Dispose()`; gọi `gameLauncher.NormalizeConfiguredLauncherPath()` khi khởi động.
- **[MainViewModel.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/ViewModels/MainViewModel.cs) & [DashboardView.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Views/DashboardView.axaml):**
  - Xóa nút 🔍 Quét tiến trình (`ScanGameCommand`) và trạng thái `IsSearchingGame`.
  - Liên kết đèn trạng thái Hero Card hoàn toàn theo gói tin mạng thụ động `_playerState.IsInGame`.
- **[SettingsViewModel.cs](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/ViewModels/SettingsViewModel.cs) & [SettingsView.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Views/SettingsView.axaml):**
  - Bỏ checkbox `Launcher_AutoConnectSetting` (không còn quét tiến trình).
  - Thêm thuộc tính `IsDirectGameExeWarningVisible` và khung cảnh báo BattlEye đỏ/vàng nếu đường dẫn trỏ thẳng `Albion-Online.exe`, kèm mô tả chế độ nghe mạng thụ động.
- **[Strings.vi-VN.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Localization/Strings.vi-VN.axaml) & [Strings.en-US.axaml](file:///c:/Users/User/Documents/CODE/AlbionDataAvalonia/AlbionDataAvalonia/Localization/Strings.en-US.axaml):**
  - Đồng bộ nhãn nút *"🚀 Mở Albion Launcher"*, watermark đường dẫn `AlbionLauncher.exe`, `Launcher_PassiveModeDesc` và `Launcher_BattlEyeWarning`.

---

## 2. Kết quả Kiểm chứng
- `Select-String` trên `AlbionDataAvalonia/Launcher/`: **0** kết quả cho `GetProcessesByName`, `GetProcesses`, `CreateToolhelp32Snapshot`, `Process32First`, `OpenProcess`, `MainModule`.
- `Select-String` trên `AlbionDataAvalonia/Network/`: **0** kết quả cho `.PostAsync(`, `.PutAsync(`, `.PatchAsync(`.
- `dotnet build -c Debug AlbionDataAvalonia.sln`: **0 Error(s)**.
- Không chạy daemon ẩn chiếm Named Mutex `"AlbionPulse"` — người dùng có thể nhấn đúp mở trực tiếp **`AlbionPulse & Game`** ngoài Desktop ngay lập tức.

---

## 3. Lưu ý Phía Hệ điều hành Windows (lỗi `Disallowed Program [Virtual Machine]`)
- Phần sửa code trên loại bỏ 100% rủi ro khởi chạy sai file game (`Albion-Online.exe`) và tách biệt hoàn toàn AlbionPulse khỏi tiến trình game.
- Nếu khi mở trực tiếp `AlbionLauncher.exe` (kể cả lúc đã tắt AlbionPulse) mà BattlEye vẫn báo `Reason: Disallowed Program [Virtual Machine]`, cần tắt các thành phần Hypervisor/Sandbox trên Windows (`Hyper-V`, `Virtual Machine Platform`, `Windows Sandbox`, hoặc ứng dụng sandbox/giả lập đang chạy nền như `codex-windows-sandbox-service`) rồi khởi động lại máy theo hướng dẫn chính thức của BattlEye FAQ.
