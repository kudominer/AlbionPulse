# 🤖 Agent Agy — Vòng 2: ⛔ Tắt hoàn toàn "gửi dữ liệu lên" (Compliance Guard)

> **Vai trò:** Bạn là **Agy** (Antigravity) — Agent phụ trách **Data Layer & Backend** trong nhóm do **Leader+QC** điều phối (Claude Code).
> **Worktree (nơi BẠN LÀM VIỆC):** `C:\Users\User\Documents\CODE\albionpulse-wt-agy` — branch `feature/agent-agy`.
> **Đối tác song song:** Omp (UI/UX) — **đang làm Vòng 2 song song**: xóa mục "Uploads" khỏi giao diện cài đặt. Bạn không được chạm file Omp sở hữu và ngược lại.
> **Đọc kỹ `docs/handoff/RULES_AGY.md` + `docs/compliance.md` + mục Compliance trong `AGENTS.md` trước khi bắt đầu.**

---

## 🎯 Nhiệm vụ Vòng 2 — RÀO CHẶN COMPLIANCE (quyết định chủ dự án: TẮT HOÀN TOÀN gửi lên, GIỮ NGUYÊN tải về)

Chủ dự án (người chủ sở hữu app) đã quyết định dứt khoát:

> **"Tắt hoàn toàn dữ liệu gửi lên và giữ nguyên dữ liệu tải về."**

Đây là một **RÀO CHẶN COMPLIANCE** và là yêu cầu hợp pháp của chủ dự án. Mục đích: loại bỏ tối đa khả năng bị SBI (nhà phát hành Albion Online) nghi ngờ, giảm tối đa rủi ro ban account. **Bạn phải làm đúng và đủ** — không sót bất kỳ luồng "gửi đi" nào.

### Ý nghĩa cụ thể (đọc kỹ):
- **GỬI LÊN = TẮT HOÀN TOÀN (bắt buộc tắt):** mọi dữ liệu mà app *đẩy ra internet* qua HTTP POST/PUT — upload giá chợ, thành tích, lễ hội, đếm người chơi, vùng đỏ, đồ nhặt được, order… — **KHÔNG được gửi ra ngoài nữa, trong mọi trường hợp, bất kể cài đặt của người dùng.**
- **TẢI VỀ = GIỮ NGUYÊN (không đụng):** mọi dữ liệu app *kéo về* để tra cứu/hiển thị — giá món đồ, ảnh món đồ, danh sách quái/địa điểm, dữ liệu legendary, kiểm tra bản cập nhật app — **phải tiếp tục hoạt động y hệt như cũ.**

### Cách thực hiện (cách sạch nhất, KHÔNG SÓT):
Thay vì sửa từng handler rất nhiều chỗ (dễ sót, dễ lỗi), hãy **chặn ngay tại 2 "cổng gửi" trung tâm** mà MỌI luồng gửi đi đều phải đi qua:
1. `AlbionDataAvalonia/Network/Services/AFMUploader.cs`
2. `AlbionDataAvalonia/Network/Uploader.cs`

Chặn ở đây nghĩa là làm cho **mọi phương thức gửi HTTP ra ngoài** trong 2 lớp này **trở thành no-op** (không gửi được gì) một cách vĩnh viễn — không phụ thuộc cấu hình, không phụ thuộc việc người dùng bật/tắt.

**Yêu cầu kỹ thuật chi tiết:**
- Trong `AFMUploader` và `Uploader`: **vô hiệu hóa toàn bộ lời gọi `PostAsync`/`SendAsync`/`UploadData` dùng để đẩy dữ liệu ra ngoài.** Có thể giữ lại khung class (để DI / handler không vỡ), nhưng mọi phương thức gửi phải trả về ngay không gửi (ví dụ trả về `UploadStatus` không thành công / log một dòng thông báo "upload disabled by policy", hoặc bỏ gọi HTTP).
- **KHÔNG break build:** các handler `Network/Events/Handlers/*.cs` và `Network/Responses/Handlers/*.cs` gọi `afmUploader.UploadXxx(...)` / `uploader.EnqueueUpload(...)` — sau khi bạn chặn cổng, chúng **vẫn phải compile** và không văng exception. Ưu tiên giữ chữ ký (signature) của các phương thức gửi để không phải sửa hàng loạt handler (trừ khi cần thiết).
- **Giữ nguyên toàn bộ logic "tải về"/tra cứu** trong `Items/**`, `Legendary/**`, `MobsService`, `Locations/**`, `ItemImageService`, `ClientUpdater.cs` (cập nhật). **Không đụng** các file đó.
- Nếu gặp **cờ cấu hình upload** trong `Settings/UserSettings.cs` (ví dụ `UploadSpecsToAfm`) khiến người dùng có thể bật/gửi — hãy **loại bỏ hoặc khóa cứng TẮT** chúng ở tầng backend (mặc định TẮT và không được gửi dù có bật). Đây là file backend bạn sở hữu.

### Cảnh báo (đọc kỹ trước khi viết code):
- Đừng **xóa** 2 lớp `AFMUploader`/`Uploader` hay đổi tên/nơi DI dùng chúng — nhiều file khác đang tham chiếu; xóa sẽ bể build và đụng file khác. **Chỉ vô hiệu hóa hành vi gửi** bên trong.
- Đừng **xóa handler** trong `Network/Events/Handlers` — giữ chúng nguyên vẹn để tránh đụng chạm lan rộng; chặn hạ nguồn ở cổng gửi là đủ.
- **Tuyệt đối không thay đổi hành vi bắt gói (capture) của game** — phần nghe dữ liệu mạng phải giữ nguyên, chỉ chặn phần đẩy ra ngoài.

---

## 📁 Phạm vi tệp BẠN ĐƯỢC PHÉP sửa (chỉ chạm chính xác các tệp này)

- `AlbionDataAvalonia/Network/Services/AFMUploader.cs`
- `AlbionDataAvalonia/Network/Uploader.cs`
- `AlbionDataAvalonia/Settings/UserSettings.cs` (CHỈ chặn/khoá cờ upload — không đổi thuộc tính không liên quan)
- Ngoài ra vì mục đích "chặn triệt để", bạn ĐƯỢC kiểm tra (đọc) các file trong `AlbionDataAvalonia/Network/Events/Handlers/**` và `Network/Responses/Handlers/**` để xác nhận không còn sót đường gửi — nhưng **KHÔNG cần sửa** chúng trừ khi thật sự cần (nếu phải sửa, giữ phạm vi tối thiểu và báo rõ trong report).
- `docs/tasks/<YYYY-MM-DD>_compliance_off_uploads/` (báo cáo riêng của bạn)

> ⛔ **TUYỆT ĐỐI KHÔNG sửa** (thuộc Omp Vòng 2 / ngoài phạm vi): `AlbionDataAvalonia/Views/**` (gồm `SettingsView.axaml`), `ViewModels/**`, `App.axaml*`, `Localization/**`, các `.csproj`, `docs/timeline.md`, `docs/handoff/**`.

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
- [ ] **MỌI** đường gửi HTTP của `AFMUploader` + `Uploader` đều thành no-op — không gửi được gì ra ngoài
- [ ] Không còn sót bất kỳ `PostAsync`/`SendAsync`/`UploadData` nào **đẩy dữ liệu người dùng ra ngoài** trong `Network/` (cho các sự kiện: market, achievements, festivities, player count, redzone, item drops…)
- [ ] Toàn bộ handler vẫn compile, DI không vỡ, không văng exception khi chạy
- [ ] Cờ cấu hình upload trong `UserSettings.cs` (nếu còn) bị loại/chặn — không cho phép gửi
- [ ] **Dữ liệu tải về giữ NGUYÊN** (không đụng `Items/**`, `Legendary/**`, `MobsService`, `Locations/**`, `ItemImageService`, `ClientUpdater.cs`)
- [ ] Chỉ đụng đúng file trong phạm vi — không chạm file Omp (Views/ViewModels/Localization/App.axaml)
- [ ] Build **0 Error**
- [ ] Báo cáo walkthrough đầy đủ (liệt kê từng đường gửi bạn đã chặn)

---

## 📤 Bàn giao / Báo cáo (bắt buộc — trong thư mục của bạn)
Tạo thư mục `docs/tasks/<YYYY-MM-DD>_compliance_off_uploads/` và ghi **2 file**:
1. `01_plan.md` — kế hoạch triển khai (liệt kê đầy đủ mọi đường gửi phát hiện được → cách chặn → thay đổi)
2. `03_walkthrough.md` — **báo cáo nghiệm thu**: làm gì, file nào đổi, chặn như thế nào, bằng chứng build, checklist, và **bảng liệt kê tất cả đường gửi đã khoá**.

**⛔ QUY TẮC:** KHÔNG sửa `docs/timeline.md` (tài sản của Leader — chỉ Leader mới được viết timeline). Báo cáo chỉ ghi trong thư mục `docs/tasks/` của bạn.

**Cuối cùng:** commit bằng tiếng Việt lên branch `feature/agent-agy` (KHÔNG push lên master). Chỉ commit trong worktree của bạn.
