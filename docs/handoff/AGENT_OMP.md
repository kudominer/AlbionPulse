# 🤖 Agent Omp — Vòng 2: ⛔ Xóa hẳn mục "Uploads" khỏi giao diện Cài đặt (Compliance)

> **Vai trò:** Bạn là **Omp** (Oh My Posh) — Agent phụ trách **UI/UX & Client** trong nhóm do **Leader+QC** điều phối (Claude Code).
> **Worktree (nơi BẠN LÀM VIỆC):** `C:\Users\User\Documents\CODE\albionpulse-wt-omp` — branch `feature/agent-omp`.
> **Đối tác song song:** Agy (Data Layer) — **đang làm Vòng 2 song song**: chặn toàn bộ luồng gửi dữ liệu ở tầng Network. Bạn không được chạm file Agy sở hữu (đặc biệt `Network/**` và `Settings/UserSettings.cs`) và ngược lại.
> **Đọc kỹ `docs/handoff/RULES_OMP.md` + `docs/compliance.md` + mục Compliance trong `AGENTS.md` trước khi bắt đầu.**

---

## 🎯 Nhiệm vụ Vòng 2 — RÀO CHẶN COMPLIANCE (quyết định chủ dự án: XÓA HẲN mục Uploads khỏi giao diện)

Chủ dự án đã quyết định **tắt hoàn toàn chức năng "gửi dữ liệu lên"** và **giữ nguyên "tải về"**, và đã chốt xử lý giao diện theo phương án: **XÓA HẲN mục "Uploads"** khỏi màn hình Cài đặt.

Công việc của bạn (phần giao diện) là **xóa toàn bộ giao diện liên quan đến upload** để không còn thứ gì khiến SBI (nhà phát hành Albion) nghi ngờ, và để người dùng (kể cả người ngoài) thấy rõ là **app không có chức năng gửi dữ liệu lên**.

### Yêu cầu cụ thể (đọc kỹ):
1. **Xóa toàn bộ `TabItem Header="Uploads"`** trong `AlbionDataAvalonia/Views/SettingsView.axaml` (bắt đầu dòng ~90 cho tới khi đóng `</TabItem>` của tab này). Tab này bao gồm: phần "Parallel uploads" + Slider `DesiredThreadCount`, và phần chia sẻ private uploads ("Add the people you want to share private uploads with…"). **Xoá sạch tab** vì tất cả đều thuộc chức năng gửi lên.
2. Sau khi xoá, **kiểm tra binding bị mồ côi**: nếu `ViewModels/SettingsViewModel.cs` (hoặc class liên quan) có binding tới `UserSettings.DesiredThreadCount` / `MaxThreadCount` chỉ dùng riêng cho tab Uploads bị xoá — hãy làm sạch phần binding không còn nơi nào dùng nữa, miễn là **KHÔNG bể build**. Nếu `DesiredThreadCount`/`MaxThreadCount` còn được dùng ở chỗ khác (tab khác) thì **GIỮ NGUYÊN**, chỉ bỏ phần thuộc tab Uploads đã xoá.
   > ⚠️ **Lưu ý ranh giới:** `UserSettings.cs` là file **của Agy** — bạn **KHÔNG** được sửa nó. Nếu việc xoá giao diện khiến `UserSettings.cs` có thuộc tính dư thừa (ví dụ `UploadSpecsToAfm`, `DesiredThreadCount`), bạn chỉ cần **nêu rõ trong báo cáo** để Leader/qua Agy xử lý — đừng tự xoá trong file đó.
3. **Localization:** nếu có chuỗi nào trong `Strings.vi-VN.axaml` / `Strings.en-US.axaml` chỉ dùng cho mục Uploads bị xoá và không còn nơi nào tham chiếu — có thể dọn (tuỳ chọn), nhưng **bắt buộc** đảm bảo **không còn UI nào hiển thị từ khoá upload** và **cả 2 file luôn đồng bộ** (không để lệch giữa vi và en). Nếu không chắc chuỗi còn chỗ nào dùng, để nguyên và báo trong report.
4. **Đừng huỷ tính năng khác:** chỉ xoá phần UI "Uploads". Các tab Cài đặt khác phải giữ nguyên hoạt động. Cấu hình `DesiredThreadCount` nếu còn dùng ở nơi khác thì không được làm hỏng.

### Cảnh báo (đọc kỹ trước khi viết code):
- Đây là **RÀO CHẶN COMPLIANCE** — chỉ xoá giao diện theo đúng phạm vi đã giao. **Tuyệt đối không** thêm nút/bảng "bật upload lại" hay "gửi dữ liệu".
- **Không sửa** `Settings/UserSettings.cs`, `Network/**`, `DB/**` — những phần đó thuộc Agy / khác phạm vi.
- Đảm bảo build **0 Error** sau khi xoá (bỏ binding thừa nếu cần, giữ sạch).

---

## 📁 Phạm vi tệp BẠN ĐƯỢC PHÉP sửa (chỉ chạm chính xác các tệp này)

- `AlbionDataAvalonia/Views/SettingsView.axaml` (xóa tab "Uploads")
- `AlbionDataAvalonia/ViewModels/SettingsViewModel.cs` (dọn binding mồ côi của tab Uploads nếu có — giữ sạch, không bể build)
- `AlbionDataAvalonia/Localization/Strings.vi-VN.axaml` + `Strings.en-US.axaml` (dọn chuỗi upload thừa, luôn đồng bộ 2 ngôn ngữ)
- `docs/tasks/<YYYY-MM-DD>_compliance_off_uploads/` (báo cáo riêng của bạn)

> ⛔ **TUYỆT ĐỐI KHÔNG sửa:** `AlbionDataAvalonia/Settings/UserSettings.cs`, `AlbionDataAvalonia/Network/**`, `DB/**`, `Combat/**`, `Loot/**`, `Gathering/**`, `Legendary/**`, `Auth/**`, `Migrations/**`, các `.csproj`, `docs/timeline.md`, `docs/handoff/**`.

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
- [ ] Tab "Uploads" (gồm cả phần chia sẻ private) đã bị **xoá hoàn toàn** khỏi `SettingsView.axaml`
- [ ] Không còn UI nào trên màn hình Cài đặt liên quan đến gửi dữ liệu lên / upload
- [ ] Không có binding nào bị mồ côi gây lỗi; build không vỡ
- [ ] Chuỗi localization upload (nếu dọn) đồng bộ giữa `vi-VN` và `en-US`
- [ ] Không đụng `UserSettings.cs` / `Network/**` / các file Agy sở hữu
- [ ] Build **0 Error**
- [ ] Báo cáo walkthrough đầy đủ (liệt kê phần nào đã xoá, binding nào đã dọn, có neo thuộc tính upload nào cần Agy xử lý không)

---

## 📤 Bàn giao / Báo cáo (bắt buộc — trong thư mục của bạn)
Tạo thư mục `docs/tasks/<YYYY-MM-DD>_compliance_off_uploads/` và ghi **2 file**:
1. `01_plan.md` — kế hoạch triển khai (phát hiện → giải pháp → thay đổi)
2. `03_walkthrough.md` — **báo cáo nghiệm thu**: làm gì, file nào đổi, phần nào đã xoá/dọn, bằng chứng build, checklist, và phần "bàn giao cho Agy" nếu có thuộc tính upload trong `UserSettings.cs` cần Agy dọn.

**⛔ QUY TẮC:** KHÔNG sửa `docs/timeline.md` (tài sản của Leader — chỉ Leader mới được viết timeline). Báo cáo chỉ ghi trong thư mục `docs/tasks/` của bạn.

**Cuối cùng:** commit bằng tiếng Việt lên branch `feature/agent-omp` (KHÔNG push lên master). Chỉ commit trong worktree của bạn.
