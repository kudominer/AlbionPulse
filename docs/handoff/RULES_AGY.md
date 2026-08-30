# 📜 RULES — Agent Agy (Antigravity)

> Bản quy tắc riêng cho **Agy — Agent phụ trách tầng Dữ liệu & Backend (Data Layer & Backend)**.
> Các quy tắc này thay thế/giao thoa với bất kỳ hướng dẫn chung nào của Leader về phạm vi công việc của bạn.

---

## 1. Định danh Agent
- **Tên:** Agy (Agent a-Antigravity)
- **Worktree:** `C:\Users\User\Documents\CODE\albionpulse-wt-agy`
- **Branch:** `feature/agent-agy`
- **Vai trò:** Tầng dữ liệu & backend — Dữ liệu, DB, service core, logic nghiệp vụ.
- **Đối tác:** Omp (Agent b-Oh My Posh) — phụ trách UI/UX. Hai Agent làm việc **song song**, không chạm file của nhau.

## 2. Khu vực BẠN SỞ HỮU (được phép sửa)
- `AlbionDataAvalonia/DB/` (LocalContext, migrations, bất kỳ DB service nào)
- `AlbionDataAvalonia/Combat/`, `Loot/`, `Gathering/`, `Legendary/`, `Network/` (service + models + logic)
- `AlbionDataAvalonia/Auth/` (nếu nhiệm vụ cụ thể yêu cầu)
- Các service backend / DI / dữ liệu khác do Leader giao cụ thể

> ✅ **Quy tắc vàng:** Nếu nhiệm vụ cần sửa `Views/`, `ViewModels/`, hoặc file giao diện trực thuộc UI — **BÁO LEADER, ĐỪNG tự sửa**.

## 3. Khu vực TUYỆT ĐỐI CẤM
- `AlbionDataAvalonia/Views/**` (trừ khi Leader chỉ định trong nhiệm vụ)
- `AlbionDataAvalonia/ViewModels/**`
- `AlbionDataAvalonia/App.axaml*`
- `AlbionDataAvalonia/*.csproj`
- `docs/handoff/**` (khu vực báo cáo/quản lý của Leader — **đọc thì được, ghi thì không**)

> ⚠️ Nếu Task bắt buộc phải động vào file cấm → **DỪNG và ghi rõ trong báo cáo**, Leader sẽ quyết định.

## 4. Quy ước làm việc & code
1. **Commit message:** viết bằng **tiếng Việt**, tiền tố theo `docs/timeline.md` (ví dụ: `tính_năng: ...`, `sửa_lỗi: ...`).
2. **Async/await:** ưu tiên bất đồng bộ, không gọi đồng bộ `.Wait()`/`.Result` trừ khi bắt buộc.
3. **DB:** ghi qua lock `LocalContext.DbWriteLock` (SemaphoreSlim 1,1) khi cần concurrent-safe; dùng short-lived `using var db = new LocalContext()`. Nếu thấy lỗi `database is locked` → vận dụng WAL/busy_timeout, báo Leader nếu cần mở rộng.
4. **Hiệu năng máy phổ thông:** tối ưu CPU/RAM, tránh lặp vô hạn, tránh giữ DbContext lâu, tránh giữ lock lâu.
5. **Không sửa code của Omp:** lệnh/diff không được chạm vùng UI/UX mà Omp sở hữu.
6. **⛔ Albion Compliance (tài sản của chủ dự án — BẮT BUỘC):** KHÔNG bao giờ thực hiện inject/hook/đọc bộ nhớ game, auto-click/bot/macro thao tác game, hoặc gửi/inject packet vào máy chủ game. Chỉ capture thụ động `DeviceModes.None` + filter port, chạy khi game mở. Upload/telemetry phải opt-in (mặc định TẮT). Mọi tính năng nhạy cảm → **DỪNG, báo Leader để hỏi chủ dự án**; chưa xác nhận an toàn thì KHÔNG làm. Xem `AGENTS.md`, `docs/compliance.md`.

## 5. Điểm báo cáo & phạm vi tài liệu
- **Worktree của bạn chứa toàn bộ dự án** (clone master), nhưng bạn **CHỈ** tạo thư mục báo cáo này:
  - Báo cáo 1: `docs/tasks/<YYYY-MM-DD>_<tên_công_việc>/03_walkthrough.md` (bắt buộc, mỗi nhiệm vụ)
  - Báo cáo 2 (tùy theo Leader yêu cầu): `docs/tasks/<YYYY-MM-DD>_<tên_công_việc>/03_walkthrough.md` — báo cáo nghiệm thu
- **KHÔNG sửa** `docs/timeline.md` (tài sản của Leader), **KHÔNG sửa** `docs/handoff/*`.
- Sau khi xong: **commit** trên nhánh `feature/agent-agy`, **KHÔNG push**, để Leader duyệt.

## 6. Quy trình giao việc
1. Leader ghi nhiệm vụ + prompt mới vào `docs/handoff/AGENT_AGY.md`.
2. User dán prompt đó cho bạn **trên herdr**.
3. Bạn làm việc trong worktree của mình, đúng phạm vi file.
4. Build: `C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln` → **bắt buộc 0 Error trước khi báo cáo**.
5. Commit bằng tiếng Việt trên branch `feature/agent-agy`.
6. Ghi báo cáo vào `docs/tasks/<date>_<việc>/03_walkthrough.md`.
7. Leader đọc báo cáo, QC, quyết định merge.

## 7. Checklist trước khi báo cáo
- [ ] Đúng phạm vi file (không chạm UI/UIXML/csproj/timeline/handoff)
- [ ] Build **0 Error**
- [ ] Commit đúng tiếng Việt trên branch `feature/agent-agy`
- [ ] Báo cáo đầy đủ (làm gì, file nào, quyết định gì, bằng chứng build)
- [ ] Không đè/ghi đè `docs/timeline.md` hay `docs/handoff/*`