# Danh sách công việc (Task Checklist): Combat & Loot Persistence

## Phase 1: Nghiên cứu & Thiết kế Kiến trúc
- [x] Khảo sát pattern `GatheringTrackerService` và `GatheringSessionPersistenceService` làm mô hình tham chiếu.
- [x] Khảo sát cơ chế DbContext và threading hiện tại trong `LocalContext.cs` và các service khác (`LegendaryItemTrackerService`, `AuthService`).
- [x] Thiết kế thực thể EF Core:
  - `CombatSession` (bảng `CombatSessions`)
  - `CombatEncounter` (bảng `CombatEncounters`)
  - `LootItem` (bảng `LootItems`)
- [x] Quyết định giải pháp Thread-Safety: Áp dụng `LocalContext.DbWriteLock` (`SemaphoreSlim(1, 1)`) để serialize mọi tác vụ ghi SQLite, bảo đảm an toàn dữ liệu 100% trong môi trường đa luồng không đồng bộ.

## Phase 2: Cập nhật Models & LocalContext
- [x] Tạo file `AlbionDataAvalonia/Combat/Models/CombatSessionModels.cs`:
  - Khai báo class `CombatSession` với các index và quan hệ `List<CombatEncounter>`.
  - Khai báo class `CombatEncounter` với foreign key `SessionId`.
  - Khai báo các model DTO checkpoint `CombatSessionCheckpointPayload`, `CombatTrackedEntityCheckpoint`.
- [x] Cập nhật `AlbionDataAvalonia/Loot/Models/LootModels.cs`:
  - Khai báo class `LootItem` với các index và helper method `FromRecord()`, `ToRecord()`.
- [x] Cập nhật `AlbionDataAvalonia/DB/LocalContext.cs`:
  - Thêm `DbSet<CombatSession> CombatSessions { get; set; }`
  - Thêm `DbSet<CombatEncounter> CombatEncounters { get; set; }`
  - Thêm `DbSet<LootItem> LootItems { get; set; }`
  - Thêm `public static readonly SemaphoreSlim DbWriteLock = new(1, 1);`

## Phase 3: Triển khai Checkpointing & Thread-Safety trong Services
- [x] Cập nhật `AlbionDataAvalonia/Loot/LootTrackerService.cs`:
  - Thêm phương thức nạp dữ liệu khi khởi động `InitializeRecoveryAsync()`.
  - Thêm phương thức ghi background `PersistLootRecordInBackground()`, `PersistLootRecordsInBackground()`.
  - Thêm phương thức dọn dẹp `DeletePersistedLootItemsInBackground()`.
  - Tích hợp ghi tự động khi có loot mới, khi cập nhật giá thị trường hoặc thông tin bang hội/liên minh.
- [x] Cập nhật `AlbionDataAvalonia/Combat/CombatTrackerService.cs`:
  - Đổi tên class nội bộ `CombatEncounter` -> `CombatActiveEncounter` để tránh xung đột tên với EF Entity.
  - Thêm cờ `isDirty` và định kỳ flush bằng `checkpointTimer` (chu kỳ 5 giây).
  - Thêm phương thức `SaveCheckpointInBackground(DateTime nowUtc, bool forceImmediate)` thực hiện upsert session & encounters trong `DbWriteLock`.
  - Thêm phương thức phục hồi `InitializeSessionRecoveryAsync()` tái tạo toàn bộ trạng thái combat, time buckets, player totals khi khởi động.
  - Cập nhật `Reset()` và `Dispose()` để đóng session và giải phóng tài nguyên sạch sẽ.

## Phase 4: Tạo EF Core Migration
- [x] Tạo migration `AddCombatAndLootPersistence` bằng lệnh `dotnet ef migrations add`.
- [x] Kiểm tra file migration `20260830083757_AddCombatAndLootPersistence.cs` và snapshot `LocalContextModelSnapshot.cs`.

## Phase 5: Kiểm tra biên dịch & Nghiệm thu
- [x] Chạy lệnh build kiểm tra Solution: `dotnet build -c Debug AlbionDataAvalonia.sln` -> Đạt **0 Error(s)**.
- [x] Lập tài liệu báo cáo `01_plan.md`, `02_task.md`, `03_walkthrough.md` trong `docs/tasks/2026-08-30_combat_loot_persist/`.
- [x] Commit lên nhánh `feature/agent-a-data-layer` trong worktree của Agent A.
