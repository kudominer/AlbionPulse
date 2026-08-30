# 📋 Danh sách Công việc (Task List) — ⛔ Tắt Hoàn Toàn "Gửi Dữ Liệu Lên" (Compliance Guard)

- **Nhiệm vụ:** Rào chặn Compliance: Tắt hoàn toàn dữ liệu gửi lên, giữ nguyên dữ liệu tải về
- **Agent phụ trách:** Agy (Data Layer & Backend)
- **Worktree:** `C:\Users\User\Documents\CODE\albionpulse-wt-agy`
- **Nhánh:** `feature/agent-agy`
- **Trạng thái:** ✅ Đã hoàn thành

---

## Danh sách Task chi tiết

- [x] **Task 1: Vô hiệu hóa 100% các tuyến gửi trong `AFMUploader.cs`**
  - [x] Vô hiệu hóa `UploadMarketOrder` (`POST /flipperOrders`).
  - [x] Vô hiệu hóa `SavePrivateOrderSharesAsync` (`PUT /privateOrderShares`).
  - [x] Vô hiệu hóa `Upload(ItemEstimatedMarketValueUpload)` (`POST /itemEstimatedMarketValues`).
  - [x] Vô hiệu hóa `Upload(PlayerCount)` (`POST /playercount`).
  - [x] Vô hiệu hóa `Upload(AchievementUpload)` (`POST /be/achievements`).
  - [x] Vô hiệu hóa `Upload(GlobalMultiplierUpload)` (`POST /be/globalMultiplier`).
  - [x] Vô hiệu hóa `Upload(FestivitiesUpload)` (`POST /be/festivities`).
  - [x] Xác nhận giữ nguyên `GetPrivateOrderSharesAsync` (luồng GET tra cứu).

- [x] **Task 2: Vô hiệu hóa 100% các tuyến gửi trong `Uploader.cs`**
  - [x] Vô hiệu hóa `Upload(MarketUpload)` (không gọi AFM POST lẫn Public NATS POST).
  - [x] Vô hiệu hóa `Upload(GoldPriceUpload)`.
  - [x] Vô hiệu hóa `Upload(BanditEventUpload)`.
  - [x] Vô hiệu hóa `Upload(MarketHistoriesUpload)`.
  - [x] Chặn kép no-op tại `UploadData` và `UploadWithPow` (loại bỏ giải thuật PoW ngốn CPU).

- [x] **Task 3: Khóa cứng cấu hình người dùng trong `UserSettings.cs`**
  - [x] Khóa `UploadSpecsToAfm` vĩnh viễn trả về `false`, vô hiệu hóa setter.

- [x] **Task 4: Kiểm tra Biên dịch & Rà soát Toàn vẹn**
  - [x] Chạy build solution: **0 Error**, 111 Warnings gốc.
  - [x] Rà soát ripgrep xác nhận 0 lời gọi `PostAsync`/`PutAsync`/`SendAsync` đẩy dữ liệu người dùng ra ngoài còn sót lại trong 2 lớp trên.
  - [x] Đảm bảo không xâm phạm vùng sở hữu của Omp (`Views/`, `ViewModels/`, `App.axaml*`, `.csproj`).

- [x] **Task 5: Tài liệu hóa & Bàn giao**
  - [x] Tạo `docs/tasks/2026-08-30_compliance_off_uploads/01_plan.md`.
  - [x] Tạo `docs/tasks/2026-08-30_compliance_off_uploads/02_task.md`.
  - [x] Tạo `docs/tasks/2026-08-30_compliance_off_uploads/03_walkthrough.md`.
  - [x] Commit bằng tiếng Việt trên nhánh `feature/agent-agy` (không push).
