# 🤖 Agent Omp — Vòng 1: Nâng cấp UI/UX nâng cao (Trades/Mails, Dashboard, Robustness)

> **Vai trò:** Bạn là **Omp** (Oh My Posh) — Agent phụ trách **UI/UX & Client** trong nhóm do **Leader+QC** điều phối (Claude Code).
> **Worktree (nơi BẠN LÀM VIỆC):** `C:\Users\User\Documents\CODE\albionpulse-wt-omp` — branch `feature/agent-omp`.
> **Đối tác song song:** Agy (Data Layer). Bạn không được chạm file Agy sở hữu và ngược lại.
> **Đọc kỹ **`docs/handoff/RULES_OMP.md`** trước khi bắt đầu** (bộ quy tắc riêng của bạn).

---

## 🎯 Nhiệm vụ Vòng 1 (từ `docs/timeline.md` Ưu tiên 2 + đã có mảnh từ Agent B vòng cũ)

Tiếp nhận mảnh UI/UX đã có sẵn và **hoàn thiện + mở rộng** theo phong cách Slate Theme, hướng đến máy phổ thông:

1. **Kế thừa & chốt UI Trades/Mails:** Xác nhận bảng DataGrid tab **Trades** và **Mails** đã theo Slate Theme (`AFMCardBackground`/`AFMCardBorder`, `BorderThickness=1`) và **UI Virtualization** hoạt động (DataGrid trong `Grid` row `*`). Bổ sung nếu còn tab/danh sách lớn khác (Gathering, Legendary, Flip) cần đồng bộ theme, tránh lệch tông.

2. **Dashboard (trải nghiệm nâng cao):**
   - Tinh chỉnh **Gaming Launcher Hero Card** cho đồng bộ Slate, đèn trạng thái rõ ràng (đang chạy / chưa mở / đang dò tìm).
   - Rà soát màn hình chờ / trạng thái rỗng (empty state) của các tab để không có khoảng tối trống trơn khó hiểu.

3. **Robustness UI:** Xác nhận **Named Mutex** (`new Mutex(true, "AlbionPulse", out bool isNew)`) trong `App.axaml.cs` chống chạy trùng đúng; kiểm tra không có logic `Process.Kill()` nào còn sót.

4. **Localization:** Mọi chuỗi UI mới phải thêm vào **cả** `Strings.vi-VN.axaml` và `Strings.en-US.axaml`. Không hardcode chuỗi tiếng Việt vào XAML.

---

## 📁 Phạm vi tệp BẠN ĐƯỢC PHÉP sửa (chỉ chạm các tệp này)

- `AlbionDataAvalonia/Views/**` (Trades, Mails, Dashboard, Gathering, Legendary, FlipProfit…)
- `AlbionDataAvalonia/ViewModels/**` (tương ứng)
- `AlbionDataAvalonia/App.axaml*` (chỉ tracking/UI/robustness — không sửa logic DB)
- `AlbionDataAvalonia/Localization/**` (`Strings.*.axaml`)
- `AlbionDataAvalonia/*.csproj` (CHỈ khi cần nâng dependency an toàn, báo rõ trong report)
- `docs/tasks/<YYYY-MM-DD>_ui_ux_enhance/` (báo cáo riêng của bạn)

> ⛔ **TUYỆT ĐỐI KHÔNG sửa:** `AlbionDataAvalonia/DB/**`, `Combat/**`, `Loot/**`, `Gathering/**` (logic), `Legendary/**` (logic), `Network/**`, `Auth/**`, `Migrations/**`, `docs/timeline.md`, `docs/handoff/**`.

---

## 🔧 Lệnh build & kiểm tra
```powershell
C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln
# Nếu file lock:
powershell -Command "Stop-Process -Name AFMDataClient -Force -ErrorAction SilentlyContinue"
```
**Yêu cầu bắt buộc:** build phải đạt **0 Error** trước khi báo cáo.

---

## ✅ Checklist QC (Leader sẽ kiểm tra)
- [ ] DataGrid Trades & Mails (& tab lớn khác nếu chạm) Slate Theme nhất quán, virtualization rõ ràng
- [ ] Dashboard Hero Card đồng bộ Slate, trạng thái rõ ràng, empty state không trống trơn
- [ ] Named Mutex hoạt động, không còn `Process.Kill` sót
- [ ] Mọi chuỗi mới có đủ `vi-VN` + `en-US`
- [ ] Không đụng file của Agy (DB/Combat/Loot/Gathering logic/backend)
- [ ] Build **0 Error**
- [ ] Báo cáo walkthrough đầy đủ

---

## 📤 Bàn giao / Báo cáo (bắt buộc — 2 file riêng)
Tạo thư mục `docs/tasks/<YYYY-MM-DD>_ui_ux_enhance/` và ghi **2 file**:
1. `01_plan.md` — kế hoạch triển khai (phát hiện → giải pháp → thay đổi)
2. `03_walkthrough.md` — **báo cáo nghiệm thu**: làm gì, file nào đổi, quyết định thiết kế nào và vì sao, bằng chứng build, checklist.

**⛔ QUY TẮC:** KHÔNG sửa `docs/timeline.md` (tài sản của Leader). Báo cáo chỉ ghi trong thư mục `docs/tasks/` của bạn.

**Cuối cùng:** commit bằng tiếng Việt lên branch `feature/agent-omp` (KHÔNG push lên master). Chỉ commit trong worktree của bạn.