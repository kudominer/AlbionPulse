# Dòng thời gian Dự án (Project Timeline) - AlbionPulse

Tài liệu này ghi lại toàn bộ nhật ký các mốc phát triển, nâng cấp và tối ưu hóa dự án **AlbionPulse** (tiền thân là *AlbionDataAvalonia*) theo trình tự thời gian từ lúc clone dự án.

---

## 📌 Bảng tổng quan các mốc tiến độ (Milestones)

| Thời gian | Giai đoạn / Mốc công việc | Trạng thái | Tóm tắt kết quả |
|:---|:---|:---:|:---|
| **30/08/2026 10:30** | **Khởi tạo & Khảo sát dự án** | ✅ Hoàn thành | Đọc hiểu kiến trúc Avalonia 11, SQLite/EF Core, Packet Sniffer |
| **30/08/2026 11:00** | **Thiết lập Môi trường .NET 10 SDK** | ✅ Hoàn thành | Cài đặt .NET 10.0.400, build thành công toàn bộ solution |
| **30/08/2026 11:30** | **Khởi tạo Repo & Việt hóa README** | ✅ Hoàn thành | Tạo repo GitHub `kudominer/AlbionPulse`, tạo `README_VI.md` |
| **30/08/2026 12:00** | **Kiểm chứng Network Capture (Npcap)** | ✅ Hoàn thành | Giải thích cơ chế Sniffer UDP 5056, kiểm tra hoạt động song song game |
| **30/08/2026 12:15** | **Phân tích Kiến trúc & Đề xuất Phương án** | ✅ Hoàn thành | Đưa ra 3 phương án tối ưu; User chọn **Phương án B** (Việt hóa UI) |
| **30/08/2026 12:45** | **Mở rộng Kế hoạch: Local Flip Analyzer** | ✅ Hoàn thành | Bổ sung tính năng phân tích lật đồ (FIFO, Cross-City, Tồn kho) |
| **30/08/2026 12:55** | **Triển khai Toàn diện Giai đoạn 1** | ✅ Hoàn thành | Localization, Slate Dark Theme, Flip Market View, Build 0 lỗi, Push GitHub |
| **30/08/2026 13:00** | **Quy chuẩn hóa Timeline & Global Rules** | ✅ Hoàn thành | Tạo `docs/timeline.md` và tích hợp quy tắc Timeline vào IDE Global Rules |

---

## 📝 Chi tiết từng giai đoạn

### 1. Khảo sát Kiến trúc & Phân tích Mã nguồn gốc
- **Mục tiêu:** Nắm bắt toàn bộ kiến trúc ứng dụng máy trạm Albion Free Market Data Client.
- **Kết quả khảo sát:**
  - **Framework:** .NET 10 + Avalonia UI 11 theo mô hình MVVM (CommunityToolkit.Mvvm).
  - **Lớp mạng:** Sử dụng `SharpPcap` / `Npcap` bắt gói tin UDP port `5056` (Photon Protocol), giải mã qua `AlbionParser`.
  - **Cơ sở dữ liệu:** SQLite cục bộ `%LocalAppData%\AFMDataClient\data\afmdataclient.db` qua Entity Framework Core (`LocalContext`).

---

### 2. Thiết lập Môi trường & Khởi tạo Repository Mới
- **Hành động:**
  - Tải và cấu hình `.NET SDK 10.0.400` trong môi trường người dùng (`C:\Users\User\.dotnet`).
  - Soạn thảo tài liệu hướng dẫn hoàn chỉnh bằng Tiếng Việt: [README_VI.md](file:///C:/Users/User/Documents/CODE/AlbionDataAvalonia/README_VI.md).
  - Khởi tạo Git repository công khai mới: [https://github.com/kudominer/AlbionPulse](https://github.com/kudominer/AlbionPulse).
  - Cấu hình remote `origin` trỏ về repo mới và giữ remote cũ làm `upstream`.

---

### 3. Kiểm chứng Network Sniffing & Xử lý sự cố Runtime
- **Nội dung:**
  - Giải thích nguyên lý hoạt động của driver thu thập gói tin mạng **Npcap** (Passive packet sniffing — an toàn 100% vì không can thiệp bộ nhớ game).
  - Hướng dẫn cấu hình firewall và kiểm tra tiến trình `AFMDataClient.exe` lắng nghe cổng UDP 5056 thành công.

---

### 4. Bàn Thiết kế, Lập Kế hoạch & Chốt Phương án
- **Lắng nghe yêu cầu:** Người dùng phản ánh giao diện bản gốc màu nâu tối khó đọc, chưa có tiếng Việt, thiếu tính năng phân tích lật đồ (Flip Market) ở local mà web AFM bắt trả phí.
- **Đề xuất & Thống nhất:**
  - Phân tích 3 hướng tiếp cận (A: Fix bug trước, B: UI & Việt hóa trước, C: Song song). Người dùng chọn **Phương án B**.
  - Bổ sung yêu cầu **Phân tích Lợi nhuận Flip tại Local**: Thuật toán FIFO, hỗ trợ Cross-City (mua TP này bán TP khác), theo dõi hàng tồn kho (Open Inventory) và tính thuế chuẩn (6.5% / 13%).
  - Lập và phê duyệt bản kế hoạch chi tiết: `implementation_plan_v2_vietnamese_ui_flip_profit.md`.

---

### 5. Triển khai Kỹ thuật Chi tiết

#### A. Hệ thống Đa ngôn ngữ (Localization)
- Tạo `LocalizationService.cs` quản lý hoán đổi từ điển XAML tại runtime.
- Tạo `Strings.vi-VN.axaml` và `Strings.en-US.axaml` chọn lọc giữ lại thuật ngữ game quen thuộc (*Silver, Fame, DPS, Market, Flip, Tier, ROI...*).
- Tích hợp bộ chọn ngôn ngữ vào tab Cài đặt (`SettingsView.axaml` & `SettingsViewModel.cs`).

#### B. Nâng cấp Giao diện Modern Slate/Zinc Dark Theme
- Thay thế tông màu nâu cũ trong `App.axaml` bằng bảng màu **Dark Slate/Zinc Palette** (`#18181B`, `#202024`, `#2E2E38`) tương phản cao, dịu mắt khi chơi đêm.
- Thêm `CurrencyFormatConverter.cs` định dạng số tiền Silver, Fame, DPS có phân cách hàng nghìn (`+1,250,000 Silver`).

#### C. Xây dựng Module Phân tích Lợi nhuận Flip (Local Flip Analyzer)
- **Model:** `FlipRecord.cs` (`ClosedFlip`, `OpenFlip`, `FlipSummary`).
- **Engine tính toán:** `FlipAnalyzerService.cs` xử lý ghép lệnh FIFO, khấu trừ thuế, lọc đa chiều.
- **ViewModel & View:** `FlipProfitViewModel.cs` và `FlipProfitView.axaml` cung cấp 4 thẻ chỉ số tổng quan, bộ lọc thời gian/địa điểm, toggle Cross-City và 2 bảng dữ liệu chuyển đổi mượt mà.
- **Tích hợp:** Đăng ký DI trong `App.axaml.cs` và thêm tab **Flip Market** vào thanh điều hướng `MainView.axaml` / `MainViewModel.cs`.

---

### 6. Kiểm thử, Lưu trữ Tài liệu & Đồng bộ GitHub
- **Kiểm thử biên dịch:** `C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln` đạt `0 Error(s)`.
- **Lưu trữ tài liệu:**
  - `docs/features.md`: Tài liệu đặc tả cơ chế kỹ thuật.
  - `docs/tasks/2026-08-30_vietnamese_ui_flip_profit/`: Lưu trữ vĩnh viễn `01_plan.md`, `02_task.md`, `03_walkthrough.md`.
- **Git:** Tạo commit 100% tiếng Việt `tính_năng: thêm hệ thống đa ngôn ngữ, nâng cấp giao diện Modern Slate và phân tích lợi nhuận Flip tại local` và push lên nhánh `master` của GitHub.
