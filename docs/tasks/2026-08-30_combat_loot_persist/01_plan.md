# Kế hoạch triển khai: SQLite Persistence & Thread-Safety cho Combat DPS và Loot Tracker

## 1. Bối cảnh & Mục tiêu

- **Vấn đề:** Ứng dụng AFM Data Client gặp lỗi mất dữ liệu khi mất kết nối mạng (disconnect), crash game hoặc tắt ứng dụng đột ngột. Dữ liệu Combat DPS Tracker và Loot Tracker trước đó chỉ lưu trên bộ nhớ tạm (in-memory) và bị mất hoàn toàn khi khởi động lại. Đồng thời, các tác vụ ghi SQLite đa luồng có nguy cơ gây xung đột khóa (database locked / concurrency exceptions).
- **Mục tiêu:**
  1. Persist toàn bộ dữ liệu Combat Sessions, Combat Encounters và Loot Items xuống SQLite theo mô hình checkpoint định kỳ (tham chiếu từ pattern `GatheringTrackerService`).
  2. Đảm bảo 100% **Thread-Safety** cho SQLite DbContext thông qua cơ chế serialize ghi với `SemaphoreSlim`.
  3. Cơ chế phục hồi (Recovery) tự động khi khởi động ứng dụng để tiếp tục session chưa kết thúc hoặc nạp lại lịch sử loot.
  4. Tạo EF Core Migration chuẩn (`AddCombatAndLootPersistence`).
  5. Tuân thủ nghiêm ngặt phạm vi tệp được phép chỉnh sửa (`LocalContext.cs`, `CombatTrackerService.cs`, `Combat/Models/`, `LootTrackerService.cs`, `Loot/Models/`, `Migrations/`, `docs/`).

---

## 2. Thiết kế Cơ sở dữ liệu (SQLite & Entity Framework Core)

### A. Bảng `CombatSessions`
Lưu trữ thông tin phiên chiến đấu tổng quát và metadata checkpoint:
- `Id` (Guid, Primary Key)
- `StartedAtUtc` (DateTime, Indexed)
- `EndedAtUtc` (DateTime?)
- `LastActivityAtUtc` (DateTime, Indexed)
- `UpdatedAtUtc` (DateTime)
- `ElapsedSeconds` (long)
- `IsActive` (bool, Indexed)
- `IsPaused` (bool)
- `ServerId` (int?)
- `PlayerName` (string)
- `LocationName` (string)
- `TotalDamageDealt` (long)
- `TotalDamageReceived` (long)
- `TotalHealingDone` (long)
- `TotalHealingReceived` (long)
- `TotalFameGained` (long)
- `TotalSilverGained` (long)
- `CheckpointPayloadJson` (string - lưu JSON danh sách entities, pause intervals, game time anchor, next encounter number)

### B. Bảng `CombatEncounters`
Lưu trữ từng đợt giao tranh (encounter) trong session:
- `Id` (Guid, Primary Key)
- `SessionId` (Guid, Foreign Key -> `CombatSessions.Id`, Cascade Delete, Indexed)
- `EncounterKey` (string, e.g. "encounter:1")
- `EncounterNumber` (int)
- `LocationName` (string)
- `StartedAtUtc` (DateTime, Indexed)
- `EndedAtUtc` (DateTime?)
- `ElapsedSeconds` (long)
- `IsActive` (bool)
- `TotalDamageDealt`, `TotalDamageReceived`, `TotalHealingDone`, `TotalHealingReceived`, `TotalFameGained`, `TotalSilverGained` (long)
- `PlayersJson` (string - JSON danh sách `CombatPlayerSummary`)
- `TimeBucketsJson` (string - JSON danh sách `CombatTimeBucketPoint` chứa biểu đồ DPS và participant totals)

### C. Bảng `LootItems`
Lưu trữ chi tiết từng vật phẩm loot nhặt được:
- `Id` (Guid, Primary Key)
- `PickedUpAtUtc` (DateTime, Indexed)
- `PlayerName` (string, Indexed)
- `PlayerAllianceName`, `PlayerGuildName` (string)
- `WasPartyMemberAtPickup` (bool?)
- `SourceKind` (enum `LootSourceKind`: Chest, Player, Mob, Unknown)
- `SourceName`, `SourceAllianceName`, `SourceGuildName` (string)
- `ServerId` (int?)
- `LocationName`, `LocationId` (string)
- `ItemObjectId` (long?)
- `ItemId` (int)
- `ItemUniqueName`, `ItemName` (string)
- `Quality` (int?)
- `Amount` (long)
- `EstimatedMarketValue`, `TotalEstimatedMarketValue` (long?)

---

## 3. Thiết kế Thread-Safety & SQLite Concurrency

### Lựa chọn giải pháp: `SemaphoreSlim` Async Write Lock
- **Lý do chọn `SemaphoreSlim` thay vì chỉ `IDbContextFactory`:**
  1. SQLite ở chế độ file-based là hệ CSDL đơn luồng ghi (single-writer). Dù có dùng `IDbContextFactory`, việc nhiều background task gọi `SaveChangesAsync()` song song từ các service khác nhau (Combat, Loot, Gathering, Trades) vẫn có thể gây lỗi `SQLite busy` hoặc transaction collision.
  2. Sử dụng `LocalContext.DbWriteLock` (`static readonly SemaphoreSlim(1, 1)`) đảm bảo mọi thao tác ghi/cập nhật CSDL đều được xếp hàng (serialized) tuần tự một cách an toàn mà không làm block UI thread (nhờ `await DbWriteLock.WaitAsync()`).
  3. Không can thiệp vào `App.axaml.cs` (tuân thủ giới hạn phạm vi của Agent A).
  4. Mỗi thao tác ghi/đọc mở một instance `using var db = new LocalContext()` riêng biệt trong scope bảo vệ của Semaphore, đảm bảo không rò rỉ DbContext tracking graph và giải phóng RAM tức thì.

---

## 4. Cơ chế Checkpointing & Recovery

### A. Checkpointing cho Combat Tracker:
1. **Debounce + Periodic Timer:**
   - Trong quá trình combat liên tục, các gói tin packet update dồn dập (hàng chục gói/giây). Dùng cờ `isDirty = true` và `checkpointTimer` (chu kỳ 5 giây) để định kỳ flush checkpoint xuống DB mà không gây nghẽn I/O.
   - Khi có sự kiện quan trọng (tạm dừng/tiếp tục `SetPaused`, kết thúc encounter `EndActiveEncounter`, reset `Reset`), checkpoint được lưu tức thì (`forceImmediate = true`).
2. **Dữ liệu checkpoint:**
   - Snapshot đầy đủ session, danh sách encounters, biểu đồ time buckets từng giây, player summaries, pause intervals và danh sách entities.

### B. Recovery cho Combat Tracker:
- Khi khởi động service (`InitializeSessionRecoveryAsync`):
  1. Nạp session active gần nhất từ SQLite (hoặc session trong vòng 24 giờ gần nhất).
  2. Tái tạo trạng thái entities, pause intervals, anchor game time.
  3. Khôi phục toàn bộ encounters và tái tạo chính xác các `CombatTimeBucket`, `PlayerTotals`, fame, silver.
  4. Kiểm tra encounter active: nếu đã quá thời gian idle timeout (7 giây) thì tự động đóng encounter, ngược lại kích hoạt lại idle timer để tiếp tục đo DPS.

### C. Checkpointing & Recovery cho Loot Tracker:
- Khi khởi động (`InitializeRecoveryAsync`): Nạp toàn bộ `LootItems` từ SQLite vào `records` và cập nhật UI snapshot.
- Khi có loot mới (`records.Add`): Tự động upsert vào bảng `LootItems` dưới background task.
- Khi enrich thông tin (giá chợ AFM, guild, alliance): Cập nhật tương ứng vào SQLite.
- Khi xóa loot (`Clear`): Xóa sạch bảng `LootItems` trong SQLite.

---

## 5. Kế hoạch kiểm thử & nghiệm thu

1. Biên dịch toàn bộ Solution:
   ```powershell
   "C:\Users\User\.dotnet\dotnet.exe" build -c Debug AlbionDataAvalonia.sln
   ```
   Yêu cầu: **0 Error**.
2. Kiểm tra migration EF Core:
   Migration `AddCombatAndLootPersistence` được tạo đầy đủ với 3 bảng `CombatSessions`, `CombatEncounters`, `LootItems` cùng các chỉ mục tối ưu.
3. Commit trên nhánh `feature/agent-a-data-layer` trong worktree của Agent A.
