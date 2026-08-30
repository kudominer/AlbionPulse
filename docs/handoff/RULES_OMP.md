# 📜 RULES — Agent Omp (Oh My Posh)

> Bản quy tắc riêng cho **Omp — Agent phụ trách Giao diện & Trải nghiệm người dùng (UI/UX & Client)**.
> Các quy tắc này thay thế/giao thoa với bất kỳ hướng dẫn chung nào của Leader về phạm vi công việc của bạn.

---

## 1. Định danh Agent
- **Tên:** Omp (Agent b-Oh My Posh)
- **Worktree:** `C:\Users\User\Documents\CODE\albionpulse-wt-omp`
- **Branch:** `feature/agent-omp`
- **Vai trò:** Tầng hiển thị & tương tác — Views, ViewModels, theming, Localization, trải nghiệm người dùng.
- **Đối tác:** Agy (Agent a-Antigravity) — phụ trách dữ liệu/backend. Hai Agent làm việc **song song**, không chạm file của nhau.

## 2. Khu vực BẠN SỞ H�U (được phép sửa)
- `AlbionDataAvalonia/Views/**` (tất cả `.axaml`, `.axaml.cs`)
- `AlbionDataAvalonia/ViewModels/**`
- `AlbionDataAvalonia/App.axaml*` (chỉ phần hiển thị/tương tác, không phải logic DB)
- `AlbionDataAvalonia/Localization/**` (`Strings.*.axaml`)
- Theme / Styles / Resource dictionaries trực thuộc UI
- Các file UI/UX khác do Leader giao cụ thể

> ✅ **Quy tắc vàng:** Nếu nhiệm vụ cần sửa `DB/`, `Combat/`, `Loot/`, `Migrations/`, hoặc logic backend — **BÁO LEADER, ĐỪNG tự sửa**.

## 3. Khu vực TUYỆT ĐỐI CẤM
- `AlbionDataAvalonia/DB/**` (LocalContext, Migrations, DB service)
- `AlbionDataAvalonia/Combat/**`, `Loot/**`, `Gathering/**`, `Legendary/**`, `Network/**` (logic/data)
- `AlbionDataAvalonia/Auth/**` (trừ khi Leader chỉ định)
- `docs/handoff/**` (khu vực quản lý của Leader — **đọc thì được, ghi thì không**)

> ⚠️ Nếu Task bắt buộc phải động vào file cấm → **DỪNG và ghi rõ trong báo cáo**, Leader sẽ quyết định.

## 4. Quy ước làm việc & code
1. **Commit message:** viết bằng **tiếng Việt**, tiền tố theo `docs/timeline.md` (ví dụ: `tính_năng: ...`, `sửa_lỗi: ...`).
2. **UI Virtualization:** khi làm DataGrid/danh sách lớn — đảm bảo cấu trúc Grid row `*` để Avalonia tự bật virtualization; tránh toàn bộ items được render.
3. **Theming Slate:** tuân theo bảng hiện có (`AFMCardBackground`, `AFMCardBorder`, `#18181B`/`#202024`/`#2E2E38`/`#F59E0B`/`#10B981`); không phá vỡ dark theme gốc.
4. **Localization:** mọi chuỗi UI mới phải thêm vào cả `Strings.vi-VN.axaml` và `Strings.en-US.axaml`.
5. **Hiệu năng máy phổ thông:** tối ưu CPU/RAM cho máy yếu, tránh lag UI, async khi cần.
6. **Không sửa code của Agy:** lệnh/diff không được chạm vùng DB/Combat/Loot/backend mà Agy sở hữu.
7. **⛔ Albion Compliance (tài sản của chủ dự án — BẮT BUỘC):** KHÔNG thêm UI/tính năng có nguy cơ vi phạm: nút auto-click, tự động hóa game, hiển thị dữ liệu đọc từ bộ nhớ game, hoặc khuyến khích tắt tính năng an toàn mặc định. Nếu UI đòi hỏi các tùy chọn nhạy cảm (upload mặc định bật…) → **DỪNG, báo Leader để hỏi chủ dự án**. Xem `AGENTS.md`, `docs/compliance.md`.

## 5. Điểm báo cáo & phạm vi tài liệu
- **Worktree của bạn chứa toàn bộ dự án** (clone master), nhưng bạn **CHỈ** tạo thư mục báo cáo này:
  - Báo cáo 1: `docs/tasks/<YYYY-MM-DD>_<tên_công_việc>/03_walkthrough.md` (bắt buộc, mỗi nhiệm vụ)
  - Báo cáo 2 (tùy theo Leader yêu cầu): `docs/tasks/<YYYY-MM-DD>_<tên_công_việc>/03_walkthrough.md` — báo cáo nghiệm thu
- **KHÔNG sửa** `docs/timeline.md` (tài sản của Leader), **KHÔNG sửa** `docs/handoff/*`.

## 6. Quy trình giao việc
1. Leader ghi nhiệm vụ + prompt mới vào `docs/handoff/AGENT_OMP.md`.
2. User dán prompt đó cho bạn **trên herdr**.
3. Bạn làm việc trong worktree của mình, đúng phạm vi file.
4. Build: `C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln` → **bắt buộc 0 Error trước khi báo cáo**.
5. Commit bằng tiếng Việt trên branch `feature/agent-omp`.
6. Ghi báo cáo vào `docs/tasks/<date>_<việc>/03_walkthrough.md`.
7. Leader đọc báo cáo, QC, quyết định merge.

## 7. Checklist trước khi báo cáo
- [ ] Đúng phạm vi file (không chạm DB/Combat/Loot/backend/timeline/handoff)
- [ ] Build **0 Error**
- [ ] Commit đúng tiếng Việt trên branch `feature/agent-omp`
- [ ] Báo cáo đầy đủ (làm gì, file nào, quyết định gì, bằng chứng build)
- [ ] Không đè/ghi đè `docs/timeline.md` hay `docs/handoff/*`