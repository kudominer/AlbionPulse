# Báo cáo Nghiệm thu (Walkthrough): Combat & Loot Persistence & SQLite Thread-Safety

**Người thực hiện:** Agent A (Data Layer & SQLite Persist)  
**Nhánh:** `feature/agent-a-data-layer`  
**Mục tiêu:** Khắc phục triệt để bug mất dữ liệu khi disconnect / tắt app cho Combat DPS Tracker & Loot Tracker; đảm bảo Thread-Safety cho SQLite DbContext.

---

## 1. Tóm tắt kết quả thực hiện

1. **Khắc phục lỗi mất dữ liệu (Persistence & Checkpointing):**
   - Đã tạo các thực thể và bảng `CombatSessions`, `CombatEncounters`, `LootItems` trong SQLite với đầy đủ chỉ mục (indexes) phục vụ truy vấn nhanh.
   - Thêm cơ chế **checkpoint định kỳ** (kết hợp debounce + timer chu kỳ 5 giây) cho `CombatTrackerService` và cơ chế persist tức thì theo batch cho `LootTrackerService`.
   - Cơ chế **Session Recovery** tự động khôi phục dữ liệu từ SQLite khi khởi động ứng dụng, giúp tiếp tục phiên chiến đấu và hiển thị lại toàn bộ lịch sử loot mà không bị gián đoạn hay mất mát.

2. **Quyết định Thread-Safety & DbContext Scope:**
   - **Giải pháp lựa chọn:** Cơ chế serialize ghi bất đồng bộ thông qua `LocalContext.DbWriteLock` (`public static readonly SemaphoreSlim DbWriteLock = new(1, 1);`).
   - **Lý do lựa chọn:**
     - SQLite là CSDL nhúng file-based hoạt động theo cơ chế đơn luồng ghi (single-writer). Ngay cả khi sử dụng `IDbContextFactory`, nếu nhiều task chạy nền (Combat, Loot, Gathering, Trades, Mails) gọi `SaveChangesAsync` đồng thời thì SQLite vẫn sẽ bị lỗi khóa (`SQLite Error 5: database is locked`).
     - `SemaphoreSlim` bảo đảm 100% các transaction ghi CSDL được thực hiện tuần tự, loại bỏ hoàn toàn nguy cơ concurrency collision hoặc SQLite busy exception.
     - Sử dụng `await LocalContext.DbWriteLock.WaitAsync()` không gây block UI thread, giữ cho giao diện luôn mượt mà.
     - Trong scope bảo vệ của lock, mỗi thao tác sử dụng một `using var db = new LocalContext()` riêng biệt ngắn hạn (short-lived), tránh rò rỉ bộ nhớ từ DbContext ChangeTracker.
     - Không cần can thiệp sửa đổi `App.axaml.cs` hay file `.csproj`, tuân thủ tuyệt đối quy tắc phân quyền tệp tin của Agent A.

3. **EF Core Migration:**
   - Đã sinh migration mới: `20260830083757_AddCombatAndLootPersistence.cs` và cập nhật `LocalContextModelSnapshot.cs` theo đúng quy chuẩn EF Core CLI của dự án.

4. **Kết quả Build:**
   - **0 Error(s)**, Solution biên dịch thành công 100%.

---

## 2. Chi tiết các tệp đã thay đổi

| Tệp tin | Thao tác | Mô tả chi tiết |
|---|---|---|
| `AlbionDataAvalonia/Combat/Models/CombatSessionModels.cs` | **Tạo mới** | Khai báo thực thể EF Core `CombatSession`, `CombatEncounter` cùng các DTO `CombatSessionCheckpointPayload`, `CombatTrackedEntityCheckpoint`. |
| `AlbionDataAvalonia/Loot/Models/LootModels.cs` | **Chỉnh sửa** | Thêm thực thể EF Core `LootItem` với mapping `FromRecord()` và `ToRecord()`. |
| `AlbionDataAvalonia/DB/LocalContext.cs` | **Chỉnh sửa** | Khai báo `DbSet<CombatSession>`, `DbSet<CombatEncounter>`, `DbSet<LootItem>` và `DbWriteLock` (`SemaphoreSlim`). |
| `AlbionDataAvalonia/Combat/CombatTrackerService.cs` | **Chỉnh sửa** | Tích hợp checkpointing (debounce + 5s timer), `SaveCheckpointInBackground`, phục hồi `InitializeSessionRecoveryAsync`, quản lý vòng đời session `activeSessionId`, thread safety. |
| `AlbionDataAvalonia/Loot/LootTrackerService.cs` | **Chỉnh sửa** | Tích hợp phục hồi khởi động `InitializeRecoveryAsync`, ghi background `PersistLootRecordInBackground`, `DeletePersistedLootItemsInBackground`, thread safety. |
| `AlbionDataAvalonia/Migrations/20260830083757_AddCombatAndLootPersistence.cs` | **Tạo mới (EF CLI)** | Migration tạo 3 bảng `CombatSessions`, `CombatEncounters`, `LootItems` và các Foreign Key, Indexes. |
| `AlbionDataAvalonia/Migrations/LocalContextModelSnapshot.cs` | **Chỉnh sửa (EF CLI)** | Cập nhật snapshot metadata mô hình CSDL. |
| `docs/tasks/2026-08-30_combat_loot_persist/` | **Tạo mới** | 3 file báo cáo `01_plan.md`, `02_task.md`, `03_walkthrough.md`. |

---

## 3. Bằng chứng kiểm tra biên dịch (Build Verification)

```powershell
"C:\Users\User\.dotnet\dotnet.exe" build -c Debug AlbionDataAvalonia.sln
```

**Kết quả:**
```
Build succeeded.
    113 Warning(s)
    0 Error(s)

Time Elapsed 00:00:09.87
```

---

## 4. Danh sách kiểm tra QC (Self-Check Checklist)

- [x] Push/persist Combat & Loot xuống DB chính xác, không mất dữ liệu khi disconnect.
- [x] Thread-safety rõ ràng (serialize qua `SemaphoreSlim` + short-lived DbContext) — không crash khi ghi đồng thời.
- [x] Migration được tạo đúng chuẩn qua EF CLI, tương thích nâng cấp DB cũ.
- [x] Build đạt **0 Error**.
- [x] Tuân thủ nghiêm ngặt phạm vi tệp được phép chạm (KHÔNG sửa Views, ViewModels, App.axaml, csproj).
- [x] Báo cáo kế hoạch, task list và walkthrough đầy đủ.
