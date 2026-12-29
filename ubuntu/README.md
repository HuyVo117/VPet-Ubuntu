# VPet cho Ubuntu

Bản đóng gói thú cưng ảo [VPet](https://github.com/LorisYounger/VPet) cho Ubuntu (GNOME, Wayland), kèm tiếng Việt và ba plugin mới. Cần .NET SDK 10 để build, không cần .NET để chạy.

## Cài đặt

```bash
git clone https://github.com/HuyVo117/VPet-Ubuntu.git
cd VPet-Ubuntu/ubuntu
./build.sh          # cần .NET SDK 10, lần đầu tải thêm khoảng 1,1 GB tài nguyên
./dist/install.sh   # cài hoặc cập nhật vào ~/.local/share/VPet
```

Mở bằng biểu tượng **VPet** trên Desktop hoặc trong danh sách ứng dụng. Bản lưu và cài đặt nằm cùng thư mục `~/.local/share/VPet`, cài lại không làm mất.

Gỡ cài đặt: xóa `~/.local/share/VPet`, `~/.local/share/applications/vpet.desktop` và `vpet.desktop` trên Desktop. Việc này xóa cả bản lưu.

## Plugin

Nhấp chuột phải vào pet, chọn **Thêm**.

| Plugin | Chức năng |
| --- | --- |
| Chat AI | Trò chuyện bằng giọng nói hoặc gõ chữ, bật nhạc theo yêu cầu. Xem phần dưới. |
| Hành động | Pet tự diễn mọi hoạt ảnh khi rảnh, khoảng 45 giây một lần. Vào **Hành động**, **Biểu cảm, tư thế** hoặc **Chơi, học, làm** để chọn từng cái, kể cả công việc chưa đủ cấp. Chỉ là hoạt ảnh, không cộng tiền hay kinh nghiệm. |
| Nhắc nhở | Báo thức (một lần, dạng `07:30 Dậy đi học`), nhắc uống nước, nhắc nghỉ mắt, Pomodoro 25/5 phút. Chỉ hoạt động khi VPet đang chạy, không có âm thanh. |

### Chat AI

AI mặc định là [Claude Code](https://claude.com/claude-code) đã đăng nhập trên máy, không cần API key. Mỗi câu hỏi tính vào hạn mức của tài khoản đó. Claude Code được gọi ở chế độ không có công cụ, nên không đọc được file và không chạy được lệnh. Vào **Chat AI > Cài đặt** để đổi model, tính cách, hoặc dùng API kiểu OpenAI (Ollama, OpenAI, Gemini, DeepSeek...). Pet nhớ 20 tin nhắn gần nhất.

| Mục trong menu | Tác dụng |
| --- | --- |
| Nói qua mic | Mic mở để nghe một câu, rồi tự tắt. |
| Bật / tắt luôn nghe | Mic mở suốt. Gọi "Em ơi" hoặc "Trợ lý" rồi nói, ví dụ "Em ơi, bật nhạc Sơn Tùng". Mặc định tắt. |
| Gõ chữ | Như trên nhưng gõ. |
| Bật nhạc, Dừng nhạc | Mở nhạc theo tên bài hoặc ca sĩ. |

Các câu lệnh nhạc: "bật bài ...", "thêm bài ..." (vào hàng chờ), "bài tiếp theo", "tạm dừng", "tiếp tục", "tắt nhạc", "to lên", "nhỏ lại", "âm lượng 50", "đang phát bài gì". Câu nói khác đi thì AI đoán ý.

Cần thêm các gói sau. Lệnh `node` giúp yt-dlp đọc được YouTube:

```bash
sudo apt install ffmpeg alsa-utils pipewire-bin libnotify-bin nodejs
```

Giới hạn:

- Nhạc phát ngầm, không có cửa sổ. Thông báo "Đang phát" của GNOME có nút **Tắt nhạc**.
- Nhạc bắt đầu sau khoảng 10 giây. Chỉ tìm trong kho bài hát của YouTube Music. Nhạc lấy từ YouTube bằng yt-dlp, có thể hỏng khi YouTube thay đổi; pet tự cập nhật yt-dlp rồi thử lại. Bạn tự chịu trách nhiệm tuân thủ điều khoản của YouTube.
- Pet không nghe trong lúc đang nói. Nhạc mở loa lớn làm pet nghe kém, nên dùng tai nghe.

Quyền riêng tư:

- Giọng nói được nhận dạng ngay trên máy, âm thanh không gửi đi đâu.
- Câu chữ nhận dạng được gửi tới Claude hoặc địa chỉ API đã nhập. Lệnh nhạc đơn giản được xử lý trên máy, tên bài gửi tới YouTube.
- Khi bật luôn nghe, câu không bắt đầu bằng từ gọi bị bỏ ngay.
- Key và hội thoại lưu tại `ModData/ChatAI`, chỉ tài khoản của bạn đọc được, nhưng không mã hóa.

## Cấu trúc

- `lang/vi`: bản dịch tiếng Việt, mỗi dòng có dạng `khóa tiếng Trung#bản dịch:|`.
- `plugins`: mã nguồn ba plugin. Chat AI và Nhắc nhở dùng được cả trên bản Windows, nhưng giọng nói và nhạc chỉ có trên Linux.
- `tests`: chạy bằng `dotnet run --project tests`.

Phần còn lại của repo là [VPet.MultiPlatform](https://github.com/LorisYounger/VPet.MultiPlatform), có sửa:

- `Function/GnomeEdge.cs` (mới), `MainWindow.axaml.cs`, `PetHelper.axaml.cs`: pet đi qua được mép màn hình trên GNOME.
- `Function/LinuxAudio.cs` (mới), `MainWindow.cs`: pet nhảy theo nhạc như bản Windows, với mọi chương trình đang phát tiếng (YouTube trên trình duyệt, Spotify, nhạc của pet).
- `WinDesign/winInputBox.axaml(.cs)`: ô nhập tự nhận con trỏ, ô nhiều dòng cao hơn.
- Submodule `VPet`: trỏ tới bản khớp với bản dịch.

Đã có sẵn bản clone của VPet thì chạy `VPET_ROOT=/đường/dẫn/VPet ./build.sh` để khỏi tải lại.

## Bản quyền

Mã nguồn VPet theo Apache License 2.0. Hoạt ảnh thuộc nhóm sản xuất VUP-Simulator, lấy từ <https://github.com/LorisYounger/VPet>; đọc phần bản quyền hoạt ảnh ở đó trước khi chia sẻ lại.

`build.sh` tải các thành phần sau, không kèm trong repo:

- Nhận dạng giọng nói: [zipformer-vi](https://k2-fsa.github.io/sherpa/onnx/), Apache License 2.0, chạy bằng [sherpa-onnx](https://github.com/k2-fsa/sherpa-onnx).
- Giọng đọc: Piper `vi_VN-vais1000-medium`, huấn luyện từ [VAIS-1000](https://ieee-dataport.org/documents/vais-1000-vietnamese-speech-synthesis-corpus), giấy phép [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
- Phát hiện tiếng nói: [Silero VAD](https://github.com/snakers4/silero-vad), MIT.
- [yt-dlp](https://github.com/yt-dlp/yt-dlp).
