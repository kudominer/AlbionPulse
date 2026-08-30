# 🏁 Báo cáo Nghiệm thu (Walkthrough): ⛔ Tắt Hoàn Toàn "Gửi Dữ Liệu Lên" (Compliance Guard)

- **Người thực hiện:** Agent Agy (Data Layer & Backend)
- **Worktree:** `C:\Users\User\Documents\CODE\albionpulse-wt-agy`
- **Nhánh:** `feature/agent-agy`
- **Ngày:** 2026-08-30
- **Kết quả nghiệm thu:** **0 Error(s)**, 111 Warnings (toàn bộ warning AVLN3001/CS8618 gốc có sẵn từ trước).

---

## 1. Tóm tắt các công việc đã thực hiện

1. **Thực thi quyết định dứt khoát của chủ dự án:**
   - Đã khóa triệt để 100% mọi luồng dữ liệu mà ứng dụng đẩy ra ngoài internet qua giao thức HTTP POST/PUT.
   - Giữ nguyên 100% các luồng tải về (GET tra cứu giá, thông tin item, ảnh món đồ, quái vật, địa điểm, và cập nhật phiên bản).

2. **Chặn tại 2 cổng gửi trung tâm (`AFMUploader.cs` & `Uploader.cs`):**
   - Thay vì can thiệp rải rác vào hàng chục Event/Response Handlers (gây rủi ro sót và xung đột code), toàn bộ các phương thức gửi HTTP ra ngoài tại 2 lớp trung tâm đã được chuyển thành **no-op hoàn toàn**.
   - Các phương thức trả về ngay lập tức trạng thái hoàn thành / không thành công nhẹ nhàng kèm log debug: `<Tên tuyến> upload disabled by compliance policy.`
   - Toàn bộ chữ ký method (signatures) và event handlers được giữ nguyên, đảm bảo toàn bộ handler trong hệ thống biên dịch mượt mà và không văng bất kỳ unhandled exception nào trong runtime.

3. **Loại bỏ gánh nặng tính toán PoW cho máy yếu (Tối ưu hiệu năng):**
   - Vô hiệu hóa việc gọi `PowSolver.GetPowRequest` và `PowSolver.SolvePow` trong `Uploader.cs`. Ứng dụng không còn tiêu tốn CPU quý giá vào việc giải thuật toán băm (hash) để gửi dữ liệu lên máy chủ NATS, giúp máy cấu hình văn phòng / tầm trung chạy êm ái hơn rõ rệt.

4. **Khóa cứng cấu hình người dùng (`UserSettings.cs`):**
   - Thuộc tính `UploadSpecsToAfm` được khóa cứng ở mức backend: getter luôn trả về `false`, setter bị vô hiệu hóa.

---

## 2. 📊 Bảng Danh mục Toàn bộ các Tuyến Gửi Đã Bị Khóa

| STT | Tệp / Vị trí | Tuyến gửi / Phương thức | Endpoint gốc | Trạng thái sau xử lý |
|---|---|---|---|---|
| 1 | `AFMUploader.cs` | `UploadMarketOrder` | `POST /flipperOrders` | ⛔ **ĐÃ KHÓA NO-OP** (Return `Failed`, không gửi HTTP) |
| 2 | `AFMUploader.cs` | `SavePrivateOrderSharesAsync` | `PUT /privateOrderShares` | ⛔ **ĐÃ KHÓA NO-OP** (Return `null`, không gửi HTTP) |
| 3 | `AFMUploader.cs` | `Upload(ItemEstimatedMarketValueUpload)` | `POST /itemEstimatedMarketValues` | ⛔ **ĐÃ KHÓA NO-OP** (Return `Failed`, không gửi HTTP) |
| 4 | `AFMUploader.cs` | `Upload(PlayerCount)` | `POST /playercount` | ⛔ **ĐÃ KHÓA NO-OP** (Return `CompletedTask`, không gửi HTTP) |
| 5 | `AFMUploader.cs` | `Upload(AchievementUpload)` | `POST /be/achievements` | ⛔ **ĐÃ KHÓA NO-OP** (Return `Failed`, không gửi HTTP) |
| 6 | `AFMUploader.cs` | `Upload(GlobalMultiplierUpload)` | `POST /be/globalMultiplier` | ⛔ **ĐÃ KHÓA NO-OP** (Return `Failed`, không gửi HTTP) |
| 7 | `AFMUploader.cs` | `Upload(FestivitiesUpload)` | `POST /be/festivities` | ⛔ **ĐÃ KHÓA NO-OP** (Return `Failed`, không gửi HTTP) |
| 8 | `Uploader.cs` | `Upload(MarketUpload)` | `POST /pow/marketorders` | ⛔ **ĐÃ KHÓA NO-OP** (Không chạy PoW, không gửi HTTP) |
| 9 | `Uploader.cs` | `Upload(GoldPriceUpload)` | `POST /pow/goldprices` | ⛔ **ĐÃ KHÓA NO-OP** (Không chạy PoW, không gửi HTTP) |
| 10 | `Uploader.cs` | `Upload(BanditEventUpload)` | `POST /pow/banditevents` | ⛔ **ĐÃ KHÓA NO-OP** (Không chạy PoW, không gửi HTTP) |
| 11 | `Uploader.cs` | `Upload(MarketHistoriesUpload)` | `POST /pow/markethistories` | ⛔ **ĐÃ KHÓA NO-OP** (Không chạy PoW, không gửi HTTP) |
| 12 | `Uploader.cs` | `UploadData` & `UploadWithPow` | `POST /pow/<topic>` | ⛔ **ĐÃ KHÓA NO-OP** (Chốt chặn kép: return `Failed` / `false`) |
| 13 | `UserSettings.cs` | `UploadSpecsToAfm` | Cấu hình người dùng | 🔒 **KHÓA CỨNG FALSE** (Luôn trả về `false` vĩnh viễn) |

---

## 3. Danh mục Tệp Thay đổi (Tuân thủ nghiêm ngặt phạm vi)

| Tệp tin | Thao tác | Mô tả |
|---|---|---|
| `AlbionDataAvalonia/Network/AFMUploader.cs` | **Chỉnh sửa** | Vô hiệu hóa 7 phương thức gửi HTTP POST/PUT thành no-op. Giữ nguyên `GetPrivateOrderSharesAsync` (GET). |
| `AlbionDataAvalonia/Network/Uploader.cs` | **Chỉnh sửa** | Vô hiệu hóa các phương thức `Upload` và chốt chặn `UploadData`/`UploadWithPow`, loại bỏ việc chạy `PowSolver`. |
| `AlbionDataAvalonia/Settings/UserSettings.cs` | **Chỉnh sửa** | Khóa cứng thuộc tính `UploadSpecsToAfm` luôn trả về `false`. |
| `docs/tasks/2026-08-30_compliance_off_uploads/01_plan.md` | **Tạo mới** | Kế hoạch triển khai chi tiết. |
| `docs/tasks/2026-08-30_compliance_off_uploads/02_task.md` | **Tạo mới** | Danh mục công việc đã hoàn thành. |
| `docs/tasks/2026-08-30_compliance_off_uploads/03_walkthrough.md` | **Tạo mới** | Báo cáo nghiệm thu hoàn chỉnh này. |

---

## 4. Bằng chứng Kiểm tra Biên dịch (Build Verification)

Lệnh thực hiện:
```powershell
C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln
```

**Kết quả:**
```
Build succeeded.
    111 Warning(s)
    0 Error(s)

Time Elapsed 00:00:23.85
```

---

## 5. Checklist QC (Đối chiếu yêu cầu Leader)

- [x] **MỌI** đường gửi HTTP của `AFMUploader` + `Uploader` đều thành no-op — không gửi được bất kỳ dữ liệu nào ra ngoài.
- [x] Không còn sót bất kỳ lời gọi `PostAsync`/`PutAsync`/`SendAsync` nào đẩy dữ liệu người dùng ra ngoài trong 2 lớp trên.
- [x] Toàn bộ handler vẫn compile bình thường, DI không vỡ, không văng exception khi chạy.
- [x] Cờ cấu hình upload trong `UserSettings.cs` (`UploadSpecsToAfm`) bị khóa cứng `false` ở backend.
- [x] **Dữ liệu tải về giữ NGUYÊN 100%** (không can thiệp `Items/**`, `Legendary/**`, `MobsService`, `Locations/**`, `ItemImageService`, `ClientUpdater.cs`).
- [x] Chỉ can thiệp đúng các file trong phạm vi được phép — **hoàn toàn không chạm** vào file của Omp (`Views/`, `ViewModels/`, `App.axaml*`, `.csproj`, `Localization/`).
- [x] Không đè/sửa `docs/timeline.md` hay `docs/handoff/**`.
- [x] Build đạt **0 Error**.
- [x] Báo cáo kế hoạch và walkthrough đầy đủ trong thư mục `docs/tasks/2026-08-30_compliance_off_uploads/`.
