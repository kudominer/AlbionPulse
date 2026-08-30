# Kế hoạch triển khai V3: Hệ sinh thái Khởi động Thông minh & Tự động Kết nối (Smart Launcher & Auto-Connect)

Kế hoạch này kết hợp toàn diện 3 phương án để mang lại trải nghiệm tối ưu nhất cho người dùng: không bao giờ lo quên mở app khi chơi game, hỗ trợ khởi chạy game 1-chạm ngay từ app, và tự động điều tiết tài nguyên máy tính.

---

## 1. Mục tiêu (Goals)

1. **Bộ theo dõi Tiến trình Game (Game Process Watcher):**
   - Chạy nền siêu nhẹ (0% CPU, ~15MB RAM) dưới khay hệ thống (System Tray).
   - Tự động phát hiện khi tiến trình game `Albion-Online.exe`, `Albion-Online_BE.exe` hoặc `AlbionLauncher.exe` xuất hiện -> Tự động kích hoạt bộ thu thập gói tin (Sniffer) và gửi thông báo kết nối.
   - Khi game tắt -> Tự động đưa Sniffer về chế độ ngủ (Idle) để giải phóng tài nguyên.

2. **Khởi chạy Game 1-Chạm (One-Click Game Launcher):**
   - Thêm nút bấm phong cách Gaming nổi bật trên **Dashboard**: **"🚀 Khởi chạy Albion Online"**.
   - Tự động dò tìm đường dẫn cài đặt game trên máy (qua Registry Steam, Standalone Client hoặc các thư mục mặc định `C:\Program Files\AlbionOnline`, `SteamLibrary\...`).
   - Cho phép người dùng duyệt chọn file thủ công nếu cài game ở ổ đĩa tùy biến.

3. **Tạo Shortcut Thông minh ngoài Desktop (Desktop Shortcut Generator):**
   - Cung cấp tính năng 1-click tạo icon Shortcut **"AlbionPulse & Game"** ngoài màn hình Desktop.
   - Khi click vào shortcut ngoài Desktop: Tự động khởi động `AlbionPulse` (nếu chưa chạy) rồi tự động mở game *Albion Online*.

4. **Cấu hình Cài đặt Linh hoạt (Flexible Settings):**
   - Tích hợp các tùy chọn bật/tắt trong tab **Cài đặt**:
     - `[x] Khởi động cùng Windows (chạy ẩn ở Tray)`
     - `[x] Tự động kích hoạt khi phát hiện game chạy`
     - `[x] Thông báo khi kết nối thành công với game`
     - Chọn / đổi đường dẫn file thực thi `Albion-Online.exe`.

---

## 2. Điểm cần người dùng xác nhận (User Review Required)

> [!IMPORTANT]
> **Phương thức dò tìm đường dẫn Game:** App sẽ tự động kiểm tra các vị trí cài đặt phổ biến nhất của Albion Online tại Việt Nam:
> 1. Bản Cài đặt Trực tiếp (Standalone): `C:\Program Files\AlbionOnline\game\Albion-Online.exe` (hoặc `launcher\AlbionLauncher.exe`).
> 2. Bản Steam: `...\steamapps\common\Albion Online\game\Albion-Online.exe`.
> 3. Nếu không tìm thấy tự động, app sẽ hiển thị hộp thoại chọn file để bạn chọn 1 lần duy nhất và lưu vào cài đặt.

> [!NOTE]
> **Shortcut Desktop:** Shortcut được tạo ra sẽ có icon của AlbionPulse, bấm vào sẽ kích hoạt song song cả công cụ theo dõi lẫn game.

---

## 3. Các thay đổi dự kiến (Proposed Changes)

### A. Module Launcher & Theo dõi Tiến trình (Mới)
- **[NEW]** `AlbionDataAvalonia/Launcher/GameLauncherService.cs`:
  - `DetectGameExecutablePath()`: Tự động quét Registry & thư mục ổ đĩa tìm `Albion-Online.exe`.
  - `LaunchGameAsync()`: Khởi chạy game và kích hoạt trạng thái sniffer.
  - `CreateDesktopShortcut()`: Tạo shortcut thông minh ngoài màn hình Desktop.
  - `StartProcessWatcher()`: Vòng lặp giám sát tiến trình game nhẹ nhàng định kỳ (mỗi 3–5 giây kiểm tra sự xuất hiện của `Albion-Online`).

### B. Quản lý Cài đặt & Localization
- **[MODIFY]** `AlbionDataAvalonia/Settings/UserSettings.cs`:
  - Thêm `GameExecutablePath` (string).
  - Thêm `AutoConnectOnGameStart` (bool, mặc định `true`).
  - Thêm `ShowConnectionNotifications` (bool, mặc định `true`).
- **[MODIFY]** `AlbionDataAvalonia/Localization/Strings.vi-VN.axaml` & `Strings.en-US.axaml`:
  - Bổ sung chuỗi hiển thị cho nút Launch, thông báo kết nối, cài đặt đường dẫn game.

### C. Cập nhật Giao diện (Dashboard & Settings)
- **[MODIFY]** `AlbionDataAvalonia/Views/DashboardView.axaml`:
  - Thêm Card điều khiển Gaming Launcher: Nút **"🚀 Chơi Game"**, hiển thị trạng thái phát hiện game và đường dẫn game hiện tại.
- **[MODIFY]** `AlbionDataAvalonia/Views/SettingsView.axaml` & `SettingsViewModel.cs`:
  - Thêm mục **"Cấu hình Khởi chạy Game (Game Launcher)"**: Ô chọn đường dẫn game, nút "Dò tìm tự động", nút "Tạo Shortcut ra Desktop".

### D. Tích hợp Khởi động Hệ thống
- **[MODIFY]** `AlbionDataAvalonia/App.axaml.cs`:
  - Đăng ký `GameLauncherService` vào DI container.
  - Kích hoạt `GameLauncherService.StartProcessWatcher()` khi app khởi động.

---

## 4. Kế hoạch kiểm chứng (Verification Plan)

### Kiểm tra biên dịch:
```powershell
C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln
```
Yêu cầu: `0 Error(s)`.

### Kiểm tra chức năng thực tế (Manual Verification):
1. **Kiểm tra Dò tìm Game:** Mở app, vào Dashboard hoặc Cài đặt xem app có tự động nhận diện đúng đường dẫn game Albion Online trên máy tính không.
2. **Kiểm tra Nút Chơi Game:** Bấm nút **"🚀 Khởi chạy Albion Online"** trên Dashboard -> Kiểm tra game có tự động mở lên không và Sniffer có chuyển sang trạng thái đã kết nối không.
3. **Kiểm tra Tạo Shortcut:** Bấm nút **"Tạo Shortcut ra Desktop"** -> Ra màn hình Desktop xem có xuất hiện shortcut mới không và click thử.
4. **Kiểm tra Tự động Kết nối (Process Watcher):** Tắt game, mở lại game -> Kiểm tra app có tự động phát hiện và hiển thị trạng thái kết nối không.
