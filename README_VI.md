# AlbionPulse (Albion Free Market Data Client)

[![Release](https://img.shields.io/github/v/release/JPCodeCraft/AlbionDataAvalonia)](https://github.com/JPCodeCraft/AlbionDataAvalonia/releases)
[![Downloads](https://img.shields.io/github/downloads/JPCodeCraft/AlbionDataAvalonia/total)](https://tooomm.github.io/github-release-stats/?username=jpcodecraft&repository=AlbionDataAvalonia)

> ⚠️ **LƯU Ý QUAN TRỌNG:**  
> Sau khi cài đặt và khởi động, ứng dụng sẽ **tự động thu nhỏ xuống khay hệ thống (System Tray)** ở góc phải thanh Taskbar. Hãy click vào biểu tượng ở khay hệ thống để mở giao diện!

---

## 📌 Giới thiệu dự án

**AlbionPulse** (tiền thân là *Albion Free Market Data Client*) là ứng dụng trợ lý mã nguồn mở dành cho người chơi *Albion Online*, đồng thời đóng vai trò là một client thay thế cho [The Albion Online Data Project (AODP)](https://www.albion-online-data.com/). Ứng dụng cung cấp đầy đủ chức năng thu thập dữ liệu thị trường như client chính thức nhưng sở hữu giao diện đồ họa hiện đại (Avalonia UI), trực quan, cùng nhiều bộ công cụ theo dõi hữu ích trong game.

- **Đóng góp dữ liệu cộng đồng:** Dữ liệu thị trường (giá bán, đơn đặt mua, giá vàng...) được gửi tự động về AODP để phục vụ toàn bộ cộng đồng và các trang fan-site (trừ khi người dùng tắt trong cài đặt).
- **Tránh trùng lặp:** Nếu bạn sử dụng client này, hãy gỡ cài đặt client AODP chính thức để tránh tải dữ liệu trùng lặp.
- **Hoàn toàn miễn phí & Mã nguồn mở:** Ứng dụng không bắt buộc bạn phải có tài khoản trên trang web Albion Free Market, dữ liệu bạn tải lên AODP có thể được xem bởi bất kỳ công cụ hoặc trang tính nào tiêu thụ API của AODP.

---

## ✨ Tính năng nổi bật

| Tính năng | Chi tiết |
| :--- | :--- |
| **Theo dõi Thu thập & Câu cá (Gathering & Fishing Tracker)** | Tự động ghi lại tài nguyên thu hoạch và phần thưởng câu cá, tính tổng giá trị ước tính, tốc độ Silver/giờ và xuất ảnh tóm tắt. |
| **Theo dõi Sát thương & Chiến đấu (Damage / Combat Tracker)** | Thống kê chi tiết sát thương (DPS), lượng hồi máu (HPS), sát thương nhận vào, Fame nhận được của bản thân, đồng đội và quái xung quanh. |
| **Theo dõi Hòm đồ & Nhặt đồ (Loot Tracker)** | Theo dõi nhật ký nhặt đồ của bản thân và tổ đội, ghi nhận đồ rớt từ quái hoặc rương mở được, kèm định giá thị trường ước tính. |
| **Thu thập Dữ liệu Thị trường (Market Data Collection)** | Bắt gói tin giá chợ, lịch sử giá, đơn đặt hàng từ màn hình chợ, Quick Buy trong bảng Loadout và biểu đồ giá Vàng. |
| **Theo dõi Thư thị trường (Market Mails)** | Thu thập và quản lý các thư thông báo bán hàng hoàn tất để theo dõi biến động giá và lịch sử giao dịch. |
| **Lịch sử Giao dịch tức thì (Trade History)** | Lưu trữ cục bộ toàn bộ giao dịch mua/bán tức thì vào cơ sở dữ liệu SQLite để xem lại bất cứ lúc nào. |
| **Đồng bộ Trang bị & Specs (AFM Specs Sync)** | Đồng bộ thông số chuyên môn (Specs) và hồ sơ nhân vật lên tài khoản cá nhân tại [albionfreemarket.com](https://albionfreemarket.com/). |
| **Đồ Thần thoại (Legendary Tracker)** | Theo dõi các trang bị Legendary thức tỉnh (Awakened), các thuộc tính (traits) và lịch sử định giá/bán. |
| **Tự động sao lưu Database (Auto SQLite Backup)** | Tự động nén và tạo bản sao lưu cơ sở dữ liệu sau mỗi 24 giờ. |
| **Hoạt động ngầm & Tự cập nhật** | Chạy êm ái trên khay hệ thống, hỗ trợ khởi động cùng Windows và tự động cập nhật phiên bản mới (trên Windows). |

---

## 🛠️ Kiến trúc hệ thống & Cơ chế hoạt động (Dành cho Nhà phát triển)

Dự án được xây dựng dưới dạng giải pháp đa nền tảng (Cross-platform) với cấu trúc phân tầng rõ ràng:

`
[Albion Online Game] <--- UDP Traffic ---> [Photon Server]
           │
           ▼ (SharpPcap bắt gói tin mạng qua cổng UDP)
[PacketDotNet / NetworkListenerService]
           │
           ▼ (Ráp phân mảnh & giải mã cấu trúc Photon Commands)
[AlbionParser / PhotonPackageParser / Protocol16]
           │
           ├──────► OperationRequest  (Lệnh gửi đi: Đặt lệnh mua/bán, di chuyển đồ, câu cá...)
           ├──────► OperationResponse (Phản hồi từ Server: Danh sách giá chợ, thư gửi về...)
           └──────► EventData         (Sự kiện Server: Thu hoạch, nhặt đồ, đổi máu, fame, party...)
           │
           ▼ (ReceiverBuilder định tuyến đến các Handler nghiệp vụ)
[Domain Services: Combat, Gathering, Loot, Trade, Mail, State, Legendary]
           │
           ├──────► [SQLite LocalContext] (Lưu trữ cục bộ các phiên, thư, trade)
           ├──────► [Avalonia UI / ViewModels] (Cập nhật realtime qua CommunityToolkit.Mvvm)
           └──────► [Uploader / AFMUploader] (Giải bài toán PoW và gửi dữ liệu lên AODP / AFM)
`

### Các dự án thành phần trong Solution:
1. **Albion.Network:** Lớp trung gian kết nối giữa việc bắt gói tin và xử lý giao thức Photon.
2. **PhotonPackageParser & Protocol16:** Bộ giải mã nhị phân giao thức Photon Protocol 1.6 (chuyên dụng cho Albion Online).
3. **AlbionDataAvalonia.Shared:** Khai báo bảng mã enum EventCodes và OperationCodes chuẩn của game.
4. **AlbionDataAvalonia:** Dự án chính chứa:
   - **UI / MVVM:** XAML Views, ViewModels, Converters (sử dụng Avalonia 11).
   - **Network Services & Handlers:** Lắng nghe card mạng, các class Handler tương ứng với từng Operation/Event.
   - **DB Layer:** Entity Framework Core quản lý file SQLite cục bộ (fmdataclient.db).
   - **Proof of Work (PowSolver):** Giải mã PoW để đáp ứng cơ chế chống spam/rate limit khi gửi dữ liệu lên máy chủ AODP.
5. **AlbionDataAvalonia.Desktop:** Entry point khởi chạy ứng dụng trên Windows (hỗ trợ Inno Setup).
6. **AlbionDataAvalonia.Desktop.Linux & MacOS:** Entry point và bộ script phân quyền card mạng cho Linux và macOS.

---

## 💻 Yêu cầu hệ thống

- **Hệ điều hành:**
  - **Windows & Linux:** Cấu hình bất kỳ có thể chạy mượt mà game Albion Online. Yêu cầu cài đặt driver [Npcap](https://npcap.com/) trên Windows.
  - **macOS:** macOS 14 (Sonoma) trở lên (hỗ trợ cả chip Apple Silicon M-series và Intel x64).
- **Môi trường phát triển (Build from Source):**
  - .NET 10 SDK (do cấu hình project đang target 
et10.0).

---

## 🚀 Hướng dẫn cài đặt

### 1. Windows
1. Vào mục [Releases](https://github.com/JPCodeCraft/AlbionDataAvalonia/releases) và tải file cài đặt mới nhất: AFMDataClientSetup_v_x.x.x.x.exe.
2. Chạy file cài đặt (yêu cầu cài Npcap nếu máy chưa có driver bắt gói tin).
3. Sau khi cài đặt xong, ứng dụng sẽ chạy ngầm dưới System Tray. Click vào biểu tượng icon ở khay hệ thống để mở giao diện.
4. *Gỡ cài đặt:* Sử dụng tính năng Add or remove programs mặc định của Windows.

### 2. Linux
- **Cài đặt tự động bằng lệnh (Terminal):**
  `ash
  curl -s https://api.github.com/repos/JPCodeCraft/AlbionDataAvalonia/releases/latest | jq -r '.assets[] | select(.name == AFMDataClient_Linux64_Installer.sh) | .browser_download_url' | xargs curl -L -o installer.sh && sed -i 's/\r$//' installer.sh && chmod +x installer.sh && ./installer.sh && rm installer.sh
  `
- **Gỡ cài đặt:**
  `ash
  curl -s https://api.github.com/repos/JPCodeCraft/AlbionDataAvalonia/releases/latest | jq -r '.assets[] | select(.name == AFMDataClient_Linux64_Uninstaller.sh) | .browser_download_url' | xargs curl -L -o uninstaller.sh && sed -i 's/\r$//' uninstaller.sh && chmod +x uninstaller.sh && ./uninstaller.sh && rm uninstaller.sh
  `

### 3. macOS
1. Tải bản phù hợp từ [Releases](https://github.com/JPCodeCraft/AlbionDataAvalonia/releases):
   - Apple Silicon (M1/M2/M3/M4): AFMDataClient_MacOS_arm64.app.zip
   - Chip Intel: AFMDataClient_MacOS_x64.app.zip
2. Giải nén vào thư mục Downloads.
3. Mở Terminal và gỡ cờ cách ly (quarantine) của macOS:
   `ash
   xattr -dr com.apple.quarantine ~/Downloads/AFMDataClient_MacOS.app
   `
4. Kéo thả AFMDataClient_MacOS.app vào thư mục /Applications.
5. Mở ứng dụng. Nếu ứng dụng hiển thị Capture Blocked, bấm nút **Install permissions** và nhập mật khẩu quản trị máy để cấp quyền bắt gói tin mạng cho BPF.

---

## 🔍 Chi tiết các tính năng chính

### 1. Bộ theo dõi Chiến đấu (Combat Tracker)
- Lắng nghe gói tin thay đổi chỉ số máu, fame và sự kiện giao chiến của bản thân, party, người chơi khác và quái xung quanh.
- **Chỉ số cung cấp:** Sát thương gây ra (Damage Dealt), Sát thương nhận vào (Damage Taken), Hồi máu (Healing Done/Received), Fame đạt được, DPS và HPS theo thời gian thực.
- **Biểu đồ trực quan:** Biểu đồ tương tác cho phép xem lại theo các khoảng thời gian: 1m, 5m, 10m, 30m, 1h hoặc toàn bộ phiên.
- Hỗ trợ nút **Pause** (tạm dừng tính toán mà không mất dữ liệu thực thể) và nút **Reset** (xóa dữ liệu phiên hiện tại).

### 2. Bộ theo dõi Thu thập & Câu cá (Gathering & Fishing Tracker)
- Tự động kích hoạt phiên khi bạn thu hoạch tài nguyên đầu tiên hoặc kéo thành công một phần thưởng câu cá.
- **Chỉ số cung cấp:**
  - Tổng giá trị ước tính của cả phiên (Estimated Value).
  - Tốc độ kiếm tiền theo giờ (Silver per Hour).
  - Thống kê chi tiết từng loại tài nguyên (số lượng, giá trị đơn vị, tỷ lệ sản lượng).
  - Biểu đồ biến động theo từng phút.
- **Cơ chế lưu trữ an toàn (Checkpointing):** Tiến trình được ghi liên tục xuống SQLite cục bộ. Nếu ứng dụng bị tắt đột ngột, phiên chưa hoàn thành sẽ được phục hồi và lưu vào Lịch sử (History).
- **Tự động lưu:** Nếu bạn không thu hoạch gì trong 30 phút, phiên sẽ tự động kết thúc và chuyển vào lịch sử.
- **Chia sẻ thành tích:** Hỗ trợ xuất ảnh thống kê chất lượng cao (2400x1350 PNG) để chia sẻ lên mạng xã hội hoặc Discord.

---

## ❓ Câu hỏi thường gặp (FAQ)

#### 1. Dùng ứng dụng này có bị cấm (ban) tài khoản không?
> *Quan điểm của chúng tôi rất đơn giản. Miễn là bạn chỉ nhìn và phân tích dữ liệu thì chúng tôi hoàn toàn đồng ý. Ngay khi bạn sửa đổi hoặc can thiệp vào dịch vụ của chúng tôi, chúng tôi sẽ xử lý (ví dụ: ban vĩnh viễn, khiếu nại pháp lý).*  
> — **MadDave**, Giám đốc Kỹ thuật tại Sandbox Interactive (Albion Online), 2017.

Ứng dụng này:
- ❌ **KHÔNG** chỉnh sửa file game hoặc bộ cài client của game.
- ❌ **KHÔNG** can thiệp hay đọc trộm bộ nhớ RAM của game (No memory injection).
- ❌ **KHÔNG** theo dõi vị trí người chơi khác (No radar hack).
- ❌ **KHÔNG** vẽ thêm overlay đè lên màn hình game.
- ✔️ **CHỈ BẮT GÓI TIN MẠNG THỤ ĐỘNG (Passive packet sniffing)** để đọc dữ liệu công khai của game và thị trường.

#### 2. Dữ liệu cục bộ được lưu ở đâu?
- **Windows:** C:\Users\<username>\AppData\Local\AFMDataClient
- **Linux:** ~/.local/share/AFMDataClient
- **macOS:** ~/Library/Application Support/AFMDataClient

#### 3. Làm thế nào để ứng dụng hoạt động chung với ExitLag?
Trong phần mềm ExitLag, vào mục **TOOLS** > Chuyển tùy chọn **Packets redirection method** sang chế độ: Legacy - NDIS.

---

## 🔗 Liên kết liên quan
- [The Albion Online Data Project](https://www.albion-online-data.com/)
- [Albion Free Market Website](https://albionfreemarket.com/)
- [Tác giả gốc JP CodeCraft](https://jpcodecraft.com/)
