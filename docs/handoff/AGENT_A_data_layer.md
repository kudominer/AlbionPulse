# 🤖 Agent A — Data Layer & SQLite Persist (Worktree A)

> **Vai trò:** Bạn là **Agent A** trong nhóm 2 agent do **Leader+QC** điều phối.
> **Kênh giao tiếp:** Làm việc trong worktree của bạn, cập nhật báo cáo qua các file ở cuối mục này. Mọi chỉ đạo bổ sung sẽ được Leader ghi vào đây.

## 🎯 Nhiệm vụ (từ roadmap `docs/timeline.md` — Ưu tiên 1)

Khắc phục **bug mất dữ liệu khi disconnect / tắt app**: persist **Combat DPS & Loot Tracker** xuống SQLite, và bảo đảm **thread-safety** cho DbContext.

Cụ thể:
1. **Persist Combat & Loot xuống SQLite** theo mô hình của `GatheringTrackerService` (đã có sẵn checkpoint định kỳ như là pattern tham chiếu):
   - Tạo bảng `CombatSessions`, `CombatEncounters`, `LootItems` trong `LocalContext.cs` + migration.
   - Thêm cơ chế checkpoint định kỳ để không mất dữ liệu khi văng game / đóng app.
2. **SQLite Thread-Safety & DbContext Scope:**
   - Cấu hình `IDbContextFactory<LocalContext>` **hoặc** thêm cơ chế serialize ghi qua `SemaphoreSlim` — chọn 1 trong 2, ghi rõ lý do trong báo cáo.

## 📁 Phạm vi tệp BẠN ĐƯỢC PHÉP sửa (chỉ chạm các tệp này)

- `AlbionDataAvalonia/DB/LocalContext.cs` (thêm bảng + DbSet)
- `AlbionDataAvalonia/Migrations/` (migration mới)
- `AlbionDataAvalonia/Combat/CombatTrackerService.cs`, `AlbionDataAvalonia/Combat/Models/`
- `AlbionDataAvalonia/Loot/LootTrackerService.cs`, `AlbionDataAvalonia/Loot/Models/`
- `AlbionDataAvalonia/Gathering/` (chỉ ĐỌC làm pattern tham chiếu — KHÔNG sửa)
- `docs/` (báo cáo của riêng bạn, xem mục Dưới đây)

> ⛔ **Tuyệt đối KHÔNG sửa:** `AlbionDataAvalonia/Views/**`, `ViewModels/**`, `App.axaml*`, các `.csproj`.

## 🔧 Lệnh build & kiểm tra
```powershell
C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln
# Nếu file lock:
powershell -Command "Stop-Process -Name AFMDataClient -Force -ErrorAction SilentlyContinue"
```
**Yêu cầu bắt buộc:** build phải đạt **0 Error** trước khi báo cáo hoàn tất.

## ✅ Checklist QC (Leader sẽ kiểm tra)
- [ ] Push/persist Combat & Loot xuống DB chính xác, không mất dữ liệu khi disconnect
- [ ] Thread-safety rõ ràng (factory hoặc semaphore) — không crash khi ghi đồng thời
- [ ] Migration được tạo đúng, DB cũ không bị lỗi khi nâng cấp
- [ ] Build 0 Error
- [ ] Báo cáo walkthrough đầy đủ

## 📤 Bàn giao / Báo cáo (bắt buộc)
Tạo thư mục `docs/tasks/<YYYY-MM-DD>_combat_loot_persist/` và ghi 3 file (theo chuẩn dự án):
- `01_plan.md` — plan triển khai
- `02_task.md` — danh sách công việc (checklist thực hiện)
- `03_walkthrough.md` — báo cáo nghiệm thu: làm gì, file nào đổi, kết quả build, quyết định thread-safety nào đã chọn và vì sao

**⛔ QUY TẮC QUAN TRỌNG — `docs/timeline.md` do LEADER ghi:**
- Bạn **KHÔNG ĐƯỢC SỬA** `docs/timeline.md`. File này là tài sản duy nhất của Leader (để tránh xung đột giữa 2 Agent chạy song song). Báo cáo của bạn chỉ ghi trong thư mục `docs/tasks/2026-08-30_combat_loot_persist/` ở trên.
- Nếu bạn thấy cần ghi chú dòng thời gian, hãy nêu trong `03_walkthrough.md` và Leader sẽ tự cập nhật `docs/timeline.md`.

**Cuối cùng:** commit bằng tiếng Việt lên nhánh `feature/agent-a-data-layer` (KHÔNG push lên master, KHÔNG sửa `docs/timeline.md`). Chỉ commit trong worktree của bạn.
