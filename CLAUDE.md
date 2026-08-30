# CLAUDE.md — Mở đầu & Trạng thái dự án AlbionPulse

> **MỤC ĐÍCH:** File này được Claude Code **tự động đọc** mỗi phiên. Đảm bảo phiên mới không mất ngữ cảnh.
> ⚠️ **LUÔN ĐỌC 2 DOC NÀY TRƯỚC KHI LÀM GÌ:**
> 1. **`docs/timeline.md`** — bản đồ tổng thể: kiến trúc, mốc tiến độ, bàn giao chi tiết cho Agent tiếp theo (mục 6), lộ trình backlog (mục 5).
> 2. **`docs/compliance.md`** — chính sách Albion Compliance & Ban-Risk (bất khả xâm phạm).

Dự án **AlbionPulse**: app máy trạm hỗ trợ game Albion Online — thu thập dữ liệu chợ/email/loot **thụ động** (capture UDP Photon port 5056), hoàn toàn cục bộ, có Flip Maker (lịch sử + "Quét chợ" cross-market). Stack: C# / .NET 10, Avalonia UI 11.0.10, MVVM (CommunityToolkit.Mvvm), EF Core + SQLite, SharpPcap/Npcap. Giao diện **tiếng Việt**.

> Phần "### A. Tình trạng Hiện tại & Kế hoạch kế tiếp" trong `docs/timeline.md` là nguồn sự thật duy nhất về công việc đang dở / mới / kế tiếp — hãy mở nó và làm theo.

## ⚡ Lệnh xây dựng (Environment)
- Build kiểm tra: `C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln` → phải **0 Error**.
- Nếu lỗi file lock `MSB3027` / `MSB3021` (AFMDataClient đang chạy): `powershell -Command "Stop-Process -Name AFMDataClient -Force -ErrorAction SilentlyContinue"` rồi build lại.
- Binary thực thi: `AlbionDataAvalonia.Desktop\bin\Debug\net10.0-windows\win-x64\AFMDataClient.exe`.
- Commit tiếng Việt; message theo kiểu `tính_năng:`, `sửa:`, `tài_liệu:`, `điều_phối:` (xem lịch sử git).

## 👥 Vận hành dự án: Leader + 2 Agent
- **User là chủ dự án**, không rành kỹ thuật — báo cáo bằng tiếng Việt rõ ràng, tránh thuật ngữ.
- Claude Code = **Leader + Planner + QC**. Có 2 Agent (hỗ trợ): **Agy** (data/backend) và **Omp** (UI/UX), mỗi Agent một worktree/branch riêng:
  - Agy: `C:\Users\User\Documents\CODE\albionpulse-wt-agy` (branch `feature/agent-agy`)
  - Omp: `C:\Users\User\Documents\CODE\albionpulse-wt-omp` (branch `feature/agent-omp`)
- **Cách điều phối (đã chốt):** Leader **tự phái sub-agent** (Agent tool) làm việc trực tiếp trong worktree/branch thật; user **không** cần copy-paste prompt thủ công. Leader QC qua git (không chồng file, khớp hợp đồng data/UI), merge master, build 0 Error, cập nhật timeline, push.
- **Fix nhỏ** (~vài file, logic rõ) → **Leader tự làm**; chỉ phái Agent cho task vừa/lớn.
- **`docs/timeline.md` do Leader (Claude) viết** — không giao cho Agy/Omp.
- **Trung thực với user:** nếu dùng sub-agent thì nói rõ là sub-agent, không xưng là Agent thật.

## ⛔ Cam kết bất biến (chủ dự án yêu cầu)
- **Albion Compliance** (chi tiết: `docs/compliance.md`):
  - TUYỆT ĐỐI CẤM: inject/hook/đọc bộ nhớ game; auto-click/bot/macro; gửi/inject packet.
  - **Upload / gửi dữ liệu lên LUÔN TẮT (opt-in, khóa cứng `UploadSpecsToAfm = false`)**. Tính năng mới **KHÔNG được gọi mạng** (chỉ đọc capture thụ động).
  - Tính năng nhạy cảm → **hỏi chủ dự án trước**.
- Khi xong 1 chunk: cập nhật `docs/timeline.md` + `docs/features.md`, lưu artifact vào `docs/tasks/<YYYY-MM-DD>_<feature>/`.

## 🎯 Ưu tiên / Công việc kế tiếp (nguồn sự thật: `docs/timeline.md` mục 5 & 6)
- Sau Vòng 2 (upload đã tắt) + fix "Fail all" + Flip Maker "Quét chợ" (`62689d5`): app cần **test runtime trên máy user** (mở game lướt Market + Black Market → tab Quét chợ; veri tab cũ Closed/Open Flips vẫn OK; Cài đặt không còn mục Uploads).
- Backlog đề xuất trong timeline mục 5 (chờ user yêu cầu): persist Combat/Loot v2, nâng cấp UI các tab Trades/Mails, bảo mật SQLitePCLRaw.
- Mọi việc mới: **đề xuất → chờ user chốt → làm** (người dùng sẽ yêu cầu từng bước).