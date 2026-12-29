# VPet cho Ubuntu

Thú cưng ảo sống trên màn hình Ubuntu, nói tiếng Việt, biết trò chuyện bằng giọng nói và bật nhạc khi bạn nhờ.

Dự án do [HuyVo117](https://github.com/HuyVo117) phát triển cho Ubuntu (GNOME, Wayland), dựa trên game mã nguồn mở [VPet](https://github.com/LorisYounger/VPet) và bản đa nền tảng [VPet.MultiPlatform](https://github.com/LorisYounger/VPet.MultiPlatform) của LorisYounger và cộng sự.

> **Dùng Windows?** Dự án này không có bản Windows. Hãy dùng dự án gốc: [mã nguồn VPet](https://github.com/LorisYounger/VPet) hoặc [VPet trên Steam (miễn phí)](https://store.steampowered.com/app/1920960/VPet).

## Có gì trong bản Ubuntu

- **Tiếng Việt** cho toàn bộ game: menu, cài đặt, món ăn, vật phẩm và lời thoại của pet.
- **Trò chuyện:** nói qua mic hoặc gõ chữ, pet trả lời bằng giọng nói tiếng Việt. AI mặc định là Claude Code, có thể đổi sang API kiểu OpenAI (Ollama, OpenAI, Gemini, DeepSeek...).
- **Bật nhạc theo yêu cầu:** nói "Em ơi, bật nhạc Sơn Tùng" là pet tìm và phát.
- **Nhảy theo nhạc** đang phát trên máy, kể cả YouTube trong trình duyệt hay Spotify.
- **Tự do hành động:** pet tự diễn các hoạt ảnh khi rảnh, hoặc bạn chọn từng cái trong menu.
- **Nhắc nhở:** báo thức, uống nước, nghỉ mắt, Pomodoro.
- **Chạy tốt trên GNOME Wayland:** pet đi qua được mép màn hình, ô nhập tự nhận con trỏ.
- **Bộ cài** có biểu tượng trên Desktop. Cập nhật không làm mất bản lưu.

## Cài đặt

Cần Git và .NET SDK 10 để build. Lần đầu tải thêm khoảng 1,1 GB tài nguyên.

```bash
git clone https://github.com/HuyVo117/VPet-Ubuntu.git
cd VPet-Ubuntu/ubuntu
./build.sh
./dist/install.sh
```

Để dùng giọng nói và nhạc, cài thêm:

```bash
sudo apt install ffmpeg alsa-utils pipewire-bin libnotify-bin nodejs
```

Mở bằng biểu tượng **VPet** trên Desktop, rồi nhấp chuột phải vào pet và chọn **Thêm** để thấy các tính năng mới.

Cách dùng chi tiết, giới hạn, quyền riêng tư và cách gỡ cài đặt: [ubuntu/README.md](ubuntu/README.md).

## Phần nào của ai

| Phần | Tác giả |
| --- | --- |
| [`ubuntu/`](ubuntu): bản dịch tiếng Việt, ba plugin Chat AI, Hành động, Nhắc nhở, bộ build và cài đặt, bài kiểm tra | HuyVo117 |
| Hỗ trợ GNOME Wayland, nhận biết nhạc trên Linux, sửa ô nhập (nằm trong `VPet-Simulator.MutiPlatform/`) | HuyVo117 |
| Phần còn lại của `VPet-Simulator.*` và `VPet.Solution.MultiPlatform`: lõi game và giao diện | [VPet.MultiPlatform](https://github.com/LorisYounger/VPet.MultiPlatform) |
| `VPet` (submodule): mã nguồn dùng chung, hoạt ảnh và hình ảnh | [VPet](https://github.com/LorisYounger/VPet) |

Danh sách file gốc đã sửa nằm ở [ubuntu/README.md](ubuntu/README.md#cấu-trúc).

Lỗi của bản Ubuntu, bản dịch hoặc ba plugin: báo tại [Issues của dự án này](https://github.com/HuyVo117/VPet-Ubuntu/issues), đừng báo cho dự án gốc.

## Bản quyền

Mã nguồn theo [Apache License 2.0](LICENSE), giống dự án gốc.

Hoạt ảnh và hình ảnh của pet thuộc [nhóm sản xuất VUP-Simulator](https://www.exlb.net/VUP-Simulator), lấy từ <https://github.com/LorisYounger/VPet>. Được dùng miễn phí cho mục đích phi thương mại nếu ghi nguồn kèm liên kết trên. Không được bán hoạt ảnh. Dùng thương mại hoặc chia sẻ lại thì đọc [điều khoản đầy đủ](https://github.com/LorisYounger/VPet#%E5%8A%A8%E7%94%BB%E7%89%88%E6%9D%83%E5%A3%B0%E6%98%8E%E4%B8%8E%E6%8E%88%E6%9D%83) (tiếng Trung).
