# 📋 Danh sách Công việc (Task List) — SQLite Thread-Safety & Persistence

- **Nhiệm vụ:** Hoàn thiện tầng dữ liệu (SQLite Thread-Safety & Global Persistence)
- **Agent phụ trách:** Agy (Data Layer & Backend)
- **Worktree:** `C:\Users\User\Documents\CODE\albionpulse-wt-agy`
- **Nhánh:** `feature/agent-agy`
- **Trạng thái:** ✅ Đã hoàn thành

---

## Danh sách Task chi tiết

- [x] **Task 1: Kế thừa mã nguồn Combat & Loot Persistence từ Agent A**
  - [x] Tích hợp model `CombatSessionModels.cs` và `LootModels.cs`.
  - [x] Tích hợp migration `20260830083757_AddCombatAndLootPersistence.cs` và `LocalContextModelSnapshot.cs`.
  - [x] Xác minh logic checkpoint 5s và recovery của Combat & Loot.

- [x] **Task 2: Củng cố `LocalContext.cs` (DbSets, Lock & WAL Engine)**
  - [x] Khai báo `DbWriteLock` (`SemaphoreSlim(1, 1)`).
  - [x] Cấu hình `DefaultTimeout = 5` trong SQLite connection string.
  - [x] Viết hàm `EnsureWalMode()` thực thi `PRAGMA journal_mode = WAL;`.
  - [x] Bổ sung helper `ExecuteWriteAsync`.

- [x] **Task 3: Mở rộng Thread-Safety toàn cục cho tất cả SQLite writers**
  - [x] Bọc `DbWriteLock` cho `GatheringSessionPersistenceService` (4 điểm ghi/xóa).
  - [x] Bọc `DbWriteLock` cho `LegendaryItemTrackerService` (4 điểm ghi/xóa).
  - [x] Tái cấu trúc `AuthService`: bỏ singleton `_dbContext`, dùng short-lived context + bọc `DbWriteLock`.
  - [x] Bọc `DbWriteLock` cho `TradeService` (5 phương thức ghi/xóa).
  - [x] Bọc `DbWriteLock` cho `MailService` (5 phương thức ghi/xóa).

- [x] **Task 4: Kiểm tra biên dịch & Xác thực tiêu chuẩn Karpathy**
  - [x] Chạy build solution: **0 Error**, 113 Warnings gốc.
  - [x] Xác nhận không chạm file cấm (`Views/`, `ViewModels/`, `App.axaml*`, `.csproj`, `docs/timeline.md`, `docs/handoff/**`).

- [x] **Task 5: Tài liệu hóa & Bàn giao**
  - [x] Tạo `docs/tasks/2026-08-30_sqlite_threadsafe_persist/01_plan.md`.
  - [x] Tạo `docs/tasks/2026-08-30_sqlite_threadsafe_persist/02_task.md`.
  - [x] Tạo `docs/tasks/2026-08-30_sqlite_threadsafe_persist/03_walkthrough.md`.
  - [x] Commit bằng tiếng Việt trên nhánh `feature/agent-agy` (không push).
