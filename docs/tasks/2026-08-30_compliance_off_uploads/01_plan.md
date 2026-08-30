# 📋 Kế hoạch Triển khai (Plan) — ⛔ Tắt Hoàn Toàn "Gửi Dữ Liệu Lên" (Compliance Guard)

- **Người thực hiện:** Agent Agy (Data Layer & Backend)
- **Worktree:** `C:\Users\User\Documents\CODE\albionpulse-wt-agy`
- **Nhánh:** `feature/agent-agy`
- **Ngày:** 2026-08-30

---

## 1. Bối cảnh & Rào chặn Tuân thủ (Compliance Guard)

- **Chỉ đạo của chủ dự án:** *"Tắt hoàn toàn dữ liệu gửi lên và giữ nguyên dữ liệu tải về."*
- **Mục đích tối thượng:** Loại bỏ 100% khả năng bị Sandbox Interactive (SBI) nghi ngờ qua các gói tin HTTP upload từ game client, triệt tiêu nguy cơ người dùng bị ban account, bảo vệ tài sản người chơi.
- **Quy tắc phân vùng:**
  - **Gửi lên = TẮT HOÀN TOÀN (Vĩnh viễn):** Mọi HTTP POST/PUT đẩy dữ liệu giá chợ, orders, thành tích, lễ hội, đếm người chơi, bandit event, emv… ra internet đều bị vô hiệu hóa.
  - **Tải về = GIỮ NGUYÊN (100%):** Các tác vụ tra cứu giá, thông tin item, hình ảnh vật phẩm, quái vật, địa điểm, và updater tải phiên bản mới vẫn hoạt động bình thường.

---

## 2. Rà soát Chi tiết Mọi Tuyến Gửi Phát Hiện Được

1. **`AFMUploader.cs` (AFM Ingest API):**
   - Tuyến 1: `UploadMarketOrder` (`POST /flipperOrders?contributeToPublic=...`) — Tải đơn hàng chợ tư nhân / công khai lên AFM Flipper.
   - Tuyến 2: `SavePrivateOrderSharesAsync` (`PUT /privateOrderShares`) — Đẩy cấu hình chia sẻ đơn hàng với bạn bè lên AFM.
   - Tuyến 3: `Upload(ItemEstimatedMarketValueUpload)` (`POST /itemEstimatedMarketValues`) — Đẩy giá trị thị trường ước tính (EMV) theo lô lên AFM.
   - Tuyến 4: `Upload(PlayerCount)` (`POST /playercount`) — Đẩy số lượng người chơi quan sát được theo zone lên AFM.
   - Tuyến 5: `Upload(AchievementUpload)` (`POST /be/achievements`) — Đẩy thông tin chỉ số thành tích/mastery của nhân vật lên AFM.
   - Tuyến 6: `Upload(GlobalMultiplierUpload)` (`POST /be/globalMultiplier`) — Đẩy thông số hệ số thưởng toàn cầu lên AFM.
   - Tuyến 7: `Upload(FestivitiesUpload)` (`POST /be/festivities`) — Đẩy dữ liệu lễ hội / sự kiện lên AFM.

2. **`Uploader.cs` (NATS / PoW Ingest API):**
   - Tuyến 8: `Upload(MarketUpload)` qua `UploadData` (`POST /pow/marketorders`) — Giải mã PoW và đẩy sổ lệnh chợ ra ngoài.
   - Tuyến 9: `Upload(GoldPriceUpload)` qua `UploadData` (`POST /pow/goldprices`) — Giải mã PoW và đẩy lịch sử giá vàng ra ngoài.
   - Tuyến 10: `Upload(BanditEventUpload)` qua `UploadData` (`POST /pow/banditevents`) — Giải mã PoW và đẩy dữ liệu sự kiện cướp cờ (Bandit) ra ngoài.
   - Tuyến 11: `Upload(MarketHistoriesUpload)` qua `UploadData` (`POST /pow/markethistories`) — Giải mã PoW và đẩy lịch sử biến động giá chợ ra ngoài.
   - Tuyến 12: `UploadWithPow` (`POST /pow/<topic>`) — Gửi gói tin HTTP sau khi giải toán hash PoW.

3. **`UserSettings.cs` (Cấu hình người dùng):**
   - Tuyến 13: Cờ `UploadSpecsToAfm` — Điều khiển hành vi upload spec sang AFM ở tầng giao diện/backend.

---

## 3. Giải pháp Kỹ thuật Triển khai

1. **Vô hiệu hóa trung tâm tại `AFMUploader.cs`:**
   - Thay thế thân hàm của toàn bộ 7 phương thức upload bằng no-op an toàn, trả về `Task.FromResult(UploadStatus.Failed)` hoặc `Task.CompletedTask`.
   - Giữ nguyên chữ ký method để toàn bộ các Network Event/Response Handler không bị lỗi biên dịch và không quăng unhandled exception.
   - Ghi log mức độ Debug: `AFM <tên tuyến> upload disabled by compliance policy.`

2. **Vô hiệu hóa trung tâm tại `Uploader.cs`:**
   - Thay thế thân hàm `Upload(MarketUpload)`, `Upload(GoldPriceUpload)`, `Upload(BanditEventUpload)`, `Upload(MarketHistoriesUpload)` bằng việc kích hoạt event thông báo trạng thái `UploadStatus.Failed` mà không thực thi tính toán PoW, không serialize JSON và không gửi request mạng nào.
   - Đặt `UploadData` và `UploadWithPow` trả về ngay `Failed` / `false` như chốt chặn kép.

3. **Khóa cứng cấu hình `UserSettings.cs`:**
   - Thiết lập `UploadSpecsToAfm` có getter luôn trả về `false` và setter bị khóa hoàn toàn.

4. **Kiểm tra Biên dịch & Không vi phạm phạm vi:**
   - Chạy build xác nhận đạt **0 Error**.
   - Tuyệt đối không can thiệp vào file của Agent Omp (`Views/`, `ViewModels/`, `App.axaml*`, `.csproj`), `docs/timeline.md` hay `docs/handoff/**`.
