# 📋 Kế hoạch Triển khai (Plan) — SQLite Thread-Safety & Global Persistence

- **Người thực hiện:** Agent Agy (Data Layer & Backend)
- **Worktree:** `C:\Users\User\Documents\CODE\albionpulse-wt-agy`
- **Nhánh:** `feature/agent-agy`
- **Ngày:** 2026-08-30

---

## 1. Bối cảnh & Phát hiện (Gap Analysis)

1. **Kế thừa Combat & Loot Persistence:**
   - Ở vòng trước, Agent A đã thiết lập model, migration và logic checkpoint/recovery cho Combat DPS Tracker và Loot Tracker tại branch `feature/agent-a-data-layer`.
   - Cần đưa toàn bộ các thay đổi này sang nhánh `feature/agent-agy` của worktree `albionpulse-wt-agy`.

2. **Lỗ hổng Thread-Safety toàn cục (QC chỉ ra):**
   - SQLite là cơ sở dữ liệu tệp đơn luồng ghi (single-writer). Khi nhiều tác vụ chạy nền (Combat, Loot, Gathering, Trades, Mails, Auth) đồng thời gọi `SaveChangesAsync()`, SQLite sẽ quăng lỗi:
     `Microsoft.Data.Sqlite.SqliteException (0x80004005): SQLite Error 5: 'database is locked'.`
   - Trước vòng này, `LocalContext.DbWriteLock` mới chỉ được bảo vệ cục bộ bên trong Combat và Loot. Các writer khác vẫn mở `new LocalContext()` và ghi trực tiếp ra ngoài lock.

3. **Lưới an toàn SQLite Engine (Robustness):**
   - Thiếu cấu hình `busy_timeout` (mặc định trong EF Core connection string có thể không đủ linh hoạt).
   - Thiếu cơ chế kích hoạt **WAL mode** (`PRAGMA journal_mode = WAL;`) để cho phép readers đọc đồng thời không chặn writers.

---

## 2. Giải pháp Kỹ thuật

1. **Kế thừa mã nguồn:**
   - Kế thừa toàn bộ model `CombatSessionModels.cs`, `LootModels.cs`, migration `20260830083757_AddCombatAndLootPersistence.cs` và snapshot CSDL.

2. **Củng cố `LocalContext.cs`:**
   - Thêm `public static readonly SemaphoreSlim DbWriteLock = new(1, 1);`.
   - Cấu hình SQLite connection string với `DefaultTimeout = 5` (tương đương `busy_timeout = 5000ms`).
   - Kích hoạt `PRAGMA journal_mode = WAL;` khi khởi tạo connection (`EnsureWalMode()`).
   - Cung cấp các helper `ExecuteWriteAsync` cho các tác vụ ghi đồng bộ hóa.

3. **Mở rộng bảo vệ `DbWriteLock` toàn diện:**
   - **`GatheringSessionPersistenceService`**: Bọc lock cho 4 điểm ghi (`SaveUnfinishedCheckpointAsync`, `SaveCompletedSessionAsync`, `DeleteUnfinishedCheckpointAsync`, `DeleteCompletedSessionAsync`).
   - **`LegendaryItemTrackerService`**: Bọc lock cho 4 điểm ghi (`DeleteItemsAsync`, `ProcessObservedAsync`, `UpdateLocationsAsync`, `TouchStoredItemAsync`).
   - **`AuthService`**: Loại bỏ singleton/long-lived `_dbContext`, chuyển sang short-lived context và bọc `DbWriteLock` cho `StoreRefreshToken` và `LogOut`.
   - **`TradeService`**: Bọc lock cho 5 phương thức ghi (`CleanupTradesOlderThanAsync`, `AddTradeToDb`, `DeleteTrade`, `DeleteTradesAsync`, `UpdateTradeQualityLevelsAsync`, `UpdateTradePremiumStatusAsync`).
   - **`MailService`**: Bọc lock cho 5 phương thức ghi (`CleanupMailsOlderThanAsync`, `AddMails`, `AddMailData`, `DeleteMail`, `DeleteMailsAsync`).

4. **Kiểm tra biên dịch & Tuân thủ phạm vi:**
   - Biên dịch đạt **0 Error**.
   - Tuyệt đối không chạm vào các tệp thuộc UI/UX, ViewModels, `App.axaml*`, `.csproj`, `docs/timeline.md` hay `docs/handoff/**`.
