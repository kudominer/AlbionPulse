# 🤖 Agent B — UI/UX & Robustness (Worktree B)

> **Vai trò:** Bạn là **Agent B** trong nhóm 2 agent do **Leader+QC** điều phối.
> **Kênh giao tiếp:** Làm việc trong worktree của bạn, cập nhật báo cáo qua các file ở cuối mục này. Mọi chỉ đạo bổ sung sẽ được Leader ghi vào đây.

## 🎯 Nhiệm vụ (từ roadmap `docs/timeline.md` — Ưu tiên 2)

Cải tiến **UI/UX & robustness** — KHÔNG đụng tới tầng dữ liệu (Combat/Loot/LocalContext) vì Agent A đang xử lý.

Cụ thể:
1. **Lịch sử Trade / Mails:** Nâng cấp bảng DataGrid của tab **Trades** và **Mails** theo phong cách **Slate Theme** mới, bật **UI Virtualization** để mượt trên máy phổ thông.
2. **Thay thế `CheckAppAlreadyRunning`:** Thay cơ chế `Process.Kill()` hiện tại bằng **Named Mutex** (`new Mutex(true, "AlbionPulse", out bool isNew)`).
3. **Cập nhật Dependencies bảo mật:** Nâng cấp `SQLitePCLRaw` và `Tmds.DBus.Protocol` lên phiên bản mới nhất đã vá lỗ hổng CVE.
4. **Quy tắc máy phổ thông:** Tuân thủ tối ưu CPU/RAM, async, virtualization trong `AGENTS.md`.

## 📁 Phạm vi tệp BẠN ĐƯỢC PHÉP sửa (chỉ chạm các tệp này)

- `AlbionDataAvalonia/Views/TradesView.axaml*`, `MailsView.axaml*` (DataGrid Slate + virtualization)
- `AlbionDataAvalonia/ViewModels/TradesViewModel.cs`, `MailsViewModel.cs`
- `AlbionDataAvalonia/App.axaml.cs` (thay bằng Named Mutex)
- `AlbionDataAvalonia/*.csproj` (nâng cấp SQLitePCLRaw, Tmds.DBus.Protocol)
- `docs/` (báo cáo của riêng bạn, xem mục Dưới đây)

> ⛔ **Tuyệt đối KHÔNG sửa:** `AlbionDataAvalonia/Combat/**`, `Loot/**`, `DB/LocalContext.cs`, `Migrations/**` (Agent A đang làm).

## 🔧 Lệnh build & kiểm tra
```powershell
C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln
# Nếu file lock:
powershell -Command "Stop-Process -Name AFMDataClient -Force -ErrorAction SilentlyContinue"
```
**Yêu cầu bắt buộc:** build phải đạt **0 Error** trước khi báo cáo hoàn tất. Nếu nâng cấp dependency gây lỗi tương thích, hãy dừng và báo Leader thay vì tự hạ version trong âm thầm.

## ✅ Checklist QC (Leader sẽ kiểm tra)
- [ ] DataGrid Trades & Mails theo Slate Theme, có virtualization rõ ràng
- [ ] Named Mutex hoạt động (chặn chạy trùng app đúng cách, không dùng Process.Kill)
- [ ] Dependency an toàn (CVE đã vá), build vẫn 0 Error
- [ ] Không động vào tệp của Agent A
- [ ] Báo cáo walkthrough đầy đủ

## 📤 Bàn giao / Báo cáo (bắt buộc)
Tạo thư mục `docs/tasks/<YYYY-MM-DD>_ui_ux_robustness/` và ghi 3 file (theo chuẩn dự án):
- `01_plan.md` — plan triển khai
- `02_task.md` — danh sách công việc (checklist thực hiện)
- `03_walkthrough.md` — báo cáo nghiệm thu: làm gì, file nào đổi, kết quả build, dependency nào đã lên version bao nhiêu

**⛔ QUY TẮC QUAN TRỌNG — `docs/timeline.md` do LEADER ghi:**
- Bạn **KHÔNG ĐƯỢC SỬA** `docs/timeline.md`. File này là tài sản duy nhất của Leader (để tránh xung đột giữa 2 Agent chạy song song). Báo cáo của bạn chỉ ghi trong thư mục `docs/tasks/2026-08-30_ui_ux_robustness/` ở trên.
- Nếu bạn thấy cần ghi chú dòng thời gian, hãy nêu trong `03_walkthrough.md` và Leader sẽ tự cập nhật `docs/timeline.md`.

**Cuối cùng:** commit bằng tiếng Việt lên nhánh `feature/agent-b-ui-ux` (KHÔNG push lên master, KHÔNG sửa `docs/timeline.md`). Chỉ commit trong worktree của bạn.
