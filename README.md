# VPet cho Ubuntu

Thú cưng ảo sống trên màn hình Ubuntu, nói tiếng Việt, biết trò chuyện bằng giọng nói và bật nhạc khi bạn nhờ.

Dự án do [HuyVo117](https://github.com/HuyVo117) phát triển cho Ubuntu (GNOME, Wayland), dựa trên game mã nguồn mở [VPet](https://github.com/LorisYounger/VPet) và bản đa nền tảng [VPet.MultiPlatform](https://github.com/LorisYounger/VPet.MultiPlatform) của LorisYounger và cộng sự.

**Chọn hướng dẫn cho máy của bạn:**

- [Tôi dùng Ubuntu](#cài-trên-ubuntu)
- [Tôi dùng Windows](#cài-trên-windows)
- [Đã cài xong, dùng thế nào?](#cách-dùng-hằng-ngày)
- [Gặp lỗi](#gặp-lỗi)

## Có gì trong bản Ubuntu

- **Tiếng Việt** cho toàn bộ game: menu, cài đặt, món ăn, vật phẩm và lời thoại của pet.
- **Trò chuyện:** nói qua mic hoặc gõ chữ, pet trả lời bằng giọng nói tiếng Việt. AI mặc định là Claude Code, có thể đổi sang API kiểu OpenAI (Ollama, OpenAI, Gemini, DeepSeek...).
- **Bật nhạc theo yêu cầu:** nói "Em ơi, bật nhạc Sơn Tùng" là pet tìm và phát.
- **Nhảy theo nhạc** đang phát trên máy, kể cả YouTube trong trình duyệt hay Spotify.
- **Tự do hành động:** pet tự diễn các hoạt ảnh khi rảnh, hoặc bạn chọn từng cái trong menu.
- **Nhắc nhở:** báo thức, uống nước, nghỉ mắt, Pomodoro.
- **Chạy tốt trên GNOME Wayland:** pet đi qua được mép màn hình, ô nhập tự nhận con trỏ.
- **Bộ cài** có biểu tượng trên Desktop. Cập nhật không làm mất bản lưu.

## Cài trên Ubuntu

Không cần biết lập trình. Bạn chỉ cần chép từng khối lệnh dưới đây vào Terminal.

**Trước khi bắt đầu, máy cần có:**

- Ubuntu 24.04 trở lên, bản 64-bit cho chip Intel hoặc AMD. Đã thử trên Ubuntu 26.04.
- Khoảng 8 GB ổ đĩa trống và mạng ổn định. Lần đầu tải khoảng 2 GB.
- Mật khẩu đăng nhập của máy, dùng cho lệnh `sudo`.

**Bước 1. Mở Terminal.** Nhấn `Ctrl` + `Alt` + `T`. Dán lệnh vào Terminal bằng `Ctrl` + `Shift` + `V`, rồi nhấn `Enter`.

**Bước 2. Cài các gói cần thiết.** Máy hỏi mật khẩu thì gõ vào rồi nhấn `Enter`. Lúc gõ mật khẩu, màn hình không hiện gì là bình thường.

```bash
sudo apt update
sudo apt install git curl bzip2 dotnet-sdk-10.0 ffmpeg alsa-utils pipewire-bin libnotify-bin nodejs
```

**Bước 3. Tải dự án về máy.** Dự án nằm trong thư mục `VPet-Ubuntu` ở thư mục nhà của bạn. Hãy tải bằng lệnh này, không dùng nút **Download ZIP**, vì file ZIP thiếu phần dữ liệu của game.

```bash
cd ~
git clone https://github.com/HuyVo117/VPet-Ubuntu.git
```

**Bước 4. Tạo bản chạy được.** Bước này lâu nhất, khoảng 7 phút với mạng 3 MB/giây, vì phải tải hoạt ảnh và giọng nói. Có lúc màn hình đứng yên vài phút, đó là đang tải. Đừng đóng Terminal. Khi thấy dòng bắt đầu bằng `Xong.` là được.

```bash
cd ~/VPet-Ubuntu/ubuntu
./build.sh
```

**Bước 5. Cài vào máy.** Thấy dòng bắt đầu bằng `Đã cài vào` là xong.

```bash
./dist/install.sh
```

**Bước 6. Mở VPet.** Nhấp đúp biểu tượng **VPet** trên Desktop, hoặc nhấn phím `Super` (phím Windows), gõ `VPet` rồi nhấn `Enter`. Lần mở đầu tiên chậm hơn các lần sau.

**Bước 7 (tùy chọn). Bật trò chuyện với AI.** Không làm bước này thì pet vẫn chạy, vẫn bật nhạc và nhắc nhở, chỉ không trả lời được câu hỏi. Chọn một trong hai cách:

- **Claude Code** (mặc định, cần tài khoản Claude có quyền dùng Claude Code). Chạy lệnh dưới, mở Terminal mới, gõ `claude` rồi làm theo hướng dẫn đăng nhập trên màn hình:

  ```bash
  curl -fsSL https://claude.ai/install.sh | bash
  ```

- **Dịch vụ khác** (Ollama, OpenAI, Gemini, DeepSeek...). Nhấp chuột phải vào pet, chọn **Thêm > Chat AI > Cài đặt**, nhập địa chỉ API, tên model và API key.

### Cập nhật

Thoát VPet, rồi chạy:

```bash
cd ~/VPet-Ubuntu
git pull
cd ubuntu
./build.sh
./dist/install.sh
```

Bản lưu và cài đặt của bạn được giữ nguyên.

### Gỡ cài đặt

Lệnh dưới xóa VPet **cùng toàn bộ bản lưu của pet**, không lấy lại được. Muốn giữ bản lưu thì chép thư mục `~/.local/share/VPet` ra chỗ khác trước.

```bash
rm -rf ~/.local/share/VPet ~/.local/share/applications/vpet.desktop
rm -f "$(xdg-user-dir DESKTOP)/vpet.desktop"
rm -rf ~/VPet-Ubuntu ~/.cache/vpet-voice
```

## Cài trên Windows

Dự án này không làm bản Windows. Hãy dùng bản gốc của LorisYounger, miễn phí trên Steam:

1. Chưa có Steam thì tải tại [store.steampowered.com/about](https://store.steampowered.com/about/), cài đặt rồi đăng nhập. Chưa có tài khoản thì tạo mới, miễn phí.
2. Mở trang [VPet trên Steam](https://store.steampowered.com/app/1920960/VPet) và thêm game vào thư viện.
3. Trong Steam, vào **Library**, chọn **VPet**, nhấn **Install**.
4. Tải xong, nhấn **Play**. Pet hiện trên màn hình.

Mã nguồn, tài liệu và nơi báo lỗi của bản Windows: [github.com/LorisYounger/VPet](https://github.com/LorisYounger/VPet).

Trò chuyện bằng giọng nói, bật nhạc theo yêu cầu, tự do hành động và nhắc nhở **chỉ có trong bản Ubuntu**.

### Thêm tiếng Việt cho bản Windows (tùy chọn)

Bản gốc chưa có tiếng Việt. Bạn có thể chép bản dịch của dự án này vào. Cách này chưa được thử trên máy Windows thật, nên vài chỗ chữ có thể bị tràn khung.

1. Thoát VPet.
2. [Tải file ZIP của dự án này](https://github.com/HuyVo117/VPet-Ubuntu/archive/refs/heads/main.zip) và giải nén.
3. Trong Steam, nhấp chuột phải vào **VPet**, chọn **Manage > Browse local files**. Thư mục game mở ra.
4. Trong thư mục game, mở lần lượt `mod`, `0000_core`, `lang`. Ở đó đã có sẵn thư mục `en`.
5. Từ thư mục vừa giải nén, chép thư mục `ubuntu\lang\vi` vào cạnh thư mục `en`.
6. Mở VPet, nhấp chuột phải vào pet, chọn **System > Settings**. Ở thẻ **Graphics**, đổi mục **Language** thành `vi`.
7. Thoát rồi mở lại VPet để mọi chỗ đổi sang tiếng Việt.

Muốn quay lại tiếng Anh thì đổi **Language** thành `en`.

## Cách dùng hằng ngày

![Menu của pet khi nhấp chuột phải, đang mở Thêm > Chat AI](ubuntu/images/menu.png)

Tên menu dưới đây là của bản Ubuntu.

| Bạn muốn | Cách làm |
| --- | --- |
| Mở menu | Nhấp chuột phải vào pet |
| Di chuyển pet | Nhấn giữ vào đầu pet rồi kéo |
| Cho ăn, uống, chữa bệnh | Menu **Cho ăn** |
| Xem sức khỏe, cấp độ, tiền | Menu **Bảng** |
| Cho pet ngủ, làm việc, học, chơi | Menu **Giao lưu** |
| Nói chuyện bằng mic | **Thêm > Chat AI > Nói qua mic**, rồi nói một câu |
| Gõ chữ để trò chuyện | **Thêm > Chat AI > Gõ chữ** |
| Nghe nhạc | **Thêm > Chat AI > Bật nhạc**, gõ tên bài hoặc ca sĩ |
| Gọi pet mà không cần bấm | Bật **Thêm > Chat AI > Bật / tắt luôn nghe**, rồi nói "Em ơi, bật nhạc Sơn Tùng" |
| Tắt nhạc | **Thêm > Chat AI > Dừng nhạc**, hoặc nút **Tắt nhạc** trên thông báo |
| Xem pet diễn một hành động | **Thêm > Hành động**, **Biểu cảm, tư thế** hoặc **Chơi, học, làm** |
| Pet đứng yên, không tự diễn | **Thêm > Hành động > Bật / tắt tự do** |
| Đặt báo thức, nhắc uống nước | **Thêm > Nhắc nhở** |
| Đổi kích thước, tên, ngôn ngữ | **Cài đặt > Bảng cài đặt** |
| Thoát | **Cài đặt > Thoát** |

Giới hạn, quyền riêng tư và chi tiết từng plugin: [ubuntu/README.md](ubuntu/README.md).

## Gặp lỗi

Các lỗi dưới đây là của bản Ubuntu.

| Hiện tượng | Cách xử lý |
| --- | --- |
| `Unable to locate package dotnet-sdk-10.0` | Máy đang dùng Ubuntu cũ hơn 24.04, hoặc chưa chạy `sudo apt update`. Với Ubuntu 22.04, chạy `sudo add-apt-repository ppa:dotnet/backports` rồi làm lại bước 2. Bản này chưa được thử. |
| `build.sh` dừng giữa chừng | Thường do mất mạng. Chạy lại `./build.sh`. |
| `VPet đang chạy. Hãy thoát VPet rồi cài lại.` | Thoát pet bằng **Cài đặt > Thoát**, đợi vài giây rồi chạy lại `./dist/install.sh`. |
| Nhấp biểu tượng trên Desktop không mở | Nhấp chuột phải vào biểu tượng, chọn **Allow Launching**. Hoặc mở VPet từ danh sách ứng dụng. |
| Nhấp biểu tượng mà không có gì xảy ra | VPet có thể đang chạy sẵn. Mỗi lúc chỉ mở được một VPet. |
| Không bật được nhạc trên Ubuntu 24.04 hoặc 25.10 | Bộ tải nhạc cần Node.js 22, còn Ubuntu cũ có bản thấp hơn. Chạy `sudo snap install node --classic --channel=22`. Cách này chưa được thử. |
| Pet không nghe thấy bạn | Vào **Settings > Sound > Input** của Ubuntu, chọn đúng mic và tăng âm lượng. Nhạc mở loa lớn cũng làm pet nghe kém. |
| Pet không trả lời câu hỏi | Mở Terminal, gõ `claude` để xem đã đăng nhập chưa. Xem bước 7. |

Vẫn không được? [Tạo Issue mới](https://github.com/HuyVo117/VPet-Ubuntu/issues), ghi phiên bản Ubuntu và chép nguyên dòng báo lỗi. Đừng đăng API key hoặc mật khẩu.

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
