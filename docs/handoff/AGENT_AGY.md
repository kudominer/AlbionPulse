      # 🤖 Agent Agy — Vòng 1: Hoàn thiện tầng Dữ liệu (SQLite Thread-Safety & Persistence)

      > **Vai trò:** Bạn là **Agy** (Antigravity) — Agent phụ trách **Data Layer & Backend** trong nhóm do **Leader+QC** điều phối (Claude Code).
      > **Worktree (nơi BẠN LÀM VIỆC):** `C:\Users\User\Documents\CODE\albionpulse-wt-agy` — branch `feature/agent-agy`.
      > **Đối tác song song:** Omp (UI/UX). Bạn không được chạm file Omp sở hữu và ngược lại.
      > **Đọc kỹ **`docs/handoff/RULES_AGY.md`** trước khi bắt đầu** (bộ quy tắc riêng của bạn).

      ---

      ## 🎯 Nhiệm vụ Vòng 1 (từ `docs/timeline.md` Ưu tiên 1 + gap QC phát hiện)

      Tiếp nhận mảnh đã có sẵn từ Agent A (vòng cũ) và **hoàn thiện triệt để** bug mất dữ liệu / văng khi ghi đồng thời:

      1. **Kế thừa mảnh Combat/Loot persistence:** Đảm bảo hệ thống checkpoint + `LocalContext.DbWriteLock` (SemaphoreSlim) ở `CombatTrackerService` và `LootTrackerService` hoạt động đúng; kiểm tra upsert theo `EncounterKey`/`Id`, phục hồi phiên (`InitializeSessionRecoveryAsync`/`InitializeRecoveryAsync`).

      2. **⭐ Mở rộng Thread-Safety toàn cục (phần QC nhấn):**
         - `LocalContext.DbWriteLock` hiện **chỉ** được dùng bởi Combat/Loot. Các **writer khác vẫn ghi thẳng `new LocalContext()` + `SaveChangesAsync()` ngoài lock** → nguy cơ `SQLite Error 5: database is locked` khi trùng thời điểm:
         - `Gathering/GatheringSessionPersistenceService.cs` (nhiều đoạn)
         - `Legendary/LegendaryItemTrackerService.cs`
         - `Auth/Services/AuthService.cs`
         - `Network/Services/` (MailService, FlipAnalyzerService, CsvExportService)
         - v.v…
         - **Bọc toàn bộ điểm ghi** bằng `LocalContext.DbWriteLock` (hoặc giải pháp serializer tương đương **an toàn, không deadlock, không block UI**). Chọn 1 cách nhất quán cho cả 2 service + writer khác, ghi rõ lý do.

      3. **SQLite robustness (lưới an toàn cuối cùng):**
         - Bật **WAL mode** (`PRAGMA journal_mode = WAL`) và **busy_timeout** trong `LocalContext.OnConfiguring` để app không văng khi 2 connection trùng ghi; giữ bật pooling nếu không trở ngại. (Tham khảo cách `DatabaseBackupService` cấu hình, nhưng KHÔNG đổi logic backup.)
         - Xác nhận **migration cũ** (`20260830083757_AddCombatAndLootPersistence`) vẫn apply được lên DB cũ, không phá dữ liệu Gathering/Trades/Auth đang có.

      ---

      ## 📁 Phạm vi tệp BẠN ĐƯỢC PHÉP sửa (chỉ chạm các tệp này)

      - `AlbionDataAvalonia/DB/LocalContext.cs` (OnConfiguring, lock)
      - `AlbionDataAvalonia/DB/DatabaseBackupService.cs` (chỉ ĐỌC tham khảo, KHÔNG sửa logic backup)
      - `AlbionDataAvalonia/Combat/**`, `Loot/**`, `Gathering/**`, `Legendary/**`, `Auth/**`, `Network/Services/**` (writers cần bọc lock)
      - `AlbionDataAvalonia/Migrations/**` (nếu cần, ưu tiên KHÔNG sinh migration mới — chỉ dùng cũ)
      - `docs/tasks/<YYYY-MM-DD>_sqlite_threadsafe_persist/` (báo cáo riêng của bạn, xem mục Dưới đây)

      > ⛔ **TUYỆT ĐỐI KHÔNG sửa:** `AlbionDataAvalonia/Views/**`, `ViewModels/**`, `App.axaml*`, các `.csproj`, `docs/timeline.md`, `docs/handoff/**`.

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
      - [ ] Toàn bộ writer ghi SQLite **đều qua lock/đồng bộ hóa** (không còn `SaveChangesAsync` trần ngoài cơ chế đảm bảo an toàn)
      - [ ] WAL + busy_timeout bật đúng trong `OnConfiguring`, build không vỡ
      - [ ] Combat/Loot persistence vẫn hoạt động, recovery & upsert không hồi quy
      - [ ] Migration cũ apply được trên DB cũ (không phá dữ liệu hiện hữu)
      - [ ] Không đụng file của Omp (Views/ViewModels/App.axaml/csproj)
      - [ ] Build **0 Error**
      - [ ] Báo cáo walkthrough đầy đủ

      ---

      ## 📤 Bàn giao / Báo cáo (bắt buộc — 2 file riêng)
      Tạo thư mục `docs/tasks/<YYYY-MM-DD>_sqlite_threadsafe_persist/` và ghi **2 file**:
      1. `01_plan.md` — kế hoạch triển khai (phát hiện → giải pháp → thay đổi)
      2. `03_walkthrough.md` — **báo cáo nghiệm thu**: làm gì, file nào đổi, chọn cơ chế nào và vì sao, bằng chứng build, checklist.

      **⛔ QUY TẮC:** KHÔNG sửa `docs/timeline.md` (tài sản của Leader). Báo cáo chỉ ghi trong thư mục `docs/tasks/` của bạn.

      **Cuối cùng:** commit bằng tiếng Việt lên branch `feature/agent-agy` (KHÔNG push lên master). Chỉ commit trong worktree của bạn.