# VPet cho Ubuntu

Bản đóng gói thú cưng ảo [VPet](https://github.com/LorisYounger/VPet) cho Ubuntu (GNOME, Wayland), kèm tiếng Việt và hai plugin mới. Cần .NET SDK 10 để build, không cần .NET để chạy.

## Cài đặt

```bash
git clone https://github.com/HuyVo117/VPet-Ubuntu.git
cd VPet-Ubuntu/ubuntu
./build.sh          # cần .NET SDK 10, lần đầu tải thêm khoảng 1 GB tài nguyên
./dist/install.sh   # cài hoặc cập nhật vào ~/.local/share/VPet
```

Mở bằng biểu tượng **VPet** trên Desktop hoặc trong danh sách ứng dụng. Bản lưu và cài đặt nằm cùng thư mục `~/.local/share/VPet`, cài lại không làm mất.

Gỡ cài đặt: xóa `~/.local/share/VPet`, `~/.local/share/applications/vpet.desktop` và `vpet.desktop` trên Desktop. Việc này xóa cả bản lưu.

## Plugin

Nhấp chuột phải vào pet, chọn **Thêm**.

| Plugin | Chức năng |
| --- | --- |
| Chat AI | Trò chuyện qua API kiểu OpenAI: Ollama, OpenAI, Gemini, DeepSeek... Vào **Chat AI > Cài đặt** để nhập địa chỉ, model, key và tính cách. Pet nhớ 20 tin nhắn gần nhất. |
| Nhắc nhở | Báo thức (một lần, dạng `07:30 Dậy đi học`), nhắc uống nước, nhắc nghỉ mắt, Pomodoro 25/5 phút. Chỉ hoạt động khi VPet đang chạy, không có âm thanh. |

Nội dung chat được gửi tới địa chỉ API đã nhập. Key và hội thoại lưu tại `ModData/ChatAI`, chỉ tài khoản của bạn đọc được, nhưng không mã hóa.

## Cấu trúc

- `lang/vi`: bản dịch tiếng Việt, mỗi dòng có dạng `khóa tiếng Trung#bản dịch:|`.
- `plugins`: mã nguồn hai plugin (dùng được cả trên bản Windows).
- `tests`: chạy bằng `dotnet run --project tests`.

Phần còn lại của repo là [VPet.MultiPlatform](https://github.com/LorisYounger/VPet.MultiPlatform), có sửa:

- `Function/GnomeEdge.cs` (mới), `MainWindow.axaml.cs`, `PetHelper.axaml.cs`: pet đi qua được mép màn hình trên GNOME.
- `WinDesign/winInputBox.axaml(.cs)`: ô nhập tự nhận con trỏ, ô nhiều dòng cao hơn.
- Submodule `VPet`: trỏ tới bản khớp với bản dịch.

Đã có sẵn bản clone của VPet thì chạy `VPET_ROOT=/đường/dẫn/VPet ./build.sh` để khỏi tải lại.

## Bản quyền

Mã nguồn VPet theo Apache License 2.0. Hoạt ảnh thuộc nhóm sản xuất VUP-Simulator, lấy từ <https://github.com/LorisYounger/VPet>; đọc phần bản quyền hoạt ảnh ở đó trước khi chia sẻ lại.
