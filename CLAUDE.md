# M Stack

App quản lý file cho Windows 10, dùng thay Explorer. C# / .NET 8 WinForms + WebView2, giao diện là HTML/CSS/JS thuần, cập nhật bằng Velopack qua GitHub Releases.

Chủ dự án là artist, không lập trình: trả lời bằng tiếng Việt, ngắn, dễ hiểu, không thuật ngữ. Nếu có cách tốt hơn yêu cầu thì đề xuất kèm lý do.

## Cách làm việc
1. Khi được bảo "mở app dev": lấy code mới nhất từ GitHub về máy, build và mở bản DEV.
2. Từ đó mọi chỉnh sửa nằm ở máy local. Sửa xong thì build và mở lại bản DEV để chủ dự án xem.
3. Cuối ngày commit và push code lên GitHub (không có `[release]`, đẩy code không phải là phát hành). Chỉ nâng version và phát hành khi chủ dự án nói "phát hành".
4. Không gửi file preview hay zip nếu không được nhờ.

Chạy DEV: `M Stack DEV.bat` (gọi `dev.ps1`, tự tải .NET SDK vào `.tools\dotnet` ở lần đầu). Tự build bằng SDK đó, đặt `DOTNET_ROOT` trỏ vào cùng thư mục. Đóng bản DEV đang chạy bằng `MStack.exe --quit`, không tắt bản đã cài. Riêng bản DEV chặn tắt máy khi còn code chưa đẩy lên GitHub (`Guard.cs`).

## Phát hành
1. Nâng `<Version>` trong `src/MStack/MStack.csproj`, ghi `release-notes.json` cùng số phiên bản (nhóm new / improved / fixed, tiếng Việt, viết cho người dùng).
2. Commit lên `main`, trong nội dung commit có `[release]`. GitHub Actions (`.github/workflows/build.yml`) test, đóng gói, thử cài / gỡ rồi tạo Release.
3. Xem Actions chạy xong và Release có file cài rồi mới báo là đã phát hành.

## Các file chính
- `src/MStack/wwwroot/app.js`, `app.css`, `index.html`: toàn bộ giao diện. `MENU` là menu chuột phải, `A` là hành động, `KEYS` là bảng phím tắt.
- `MainForm.cs`: cửa sổ và các lệnh giao diện gọi xuống (`Do`).
- `App.cs`: khởi động, khay hệ thống, thay Explorer (mở thư mục, Win+E), cập nhật.
- `Jobs.cs`, `BigCopy.cs`: hàng chờ copy / move. `Files.cs`: thao tác file.
- `Zip.cs`: nén ZIP. `Pack.cs`: nén RAR bằng WinRAR có trên máy, giải nén. `Unpack.cs`: đọc zip, rar, 7z, tar.
- `Undo.cs`: hoàn tác (`Ctrl+Z`). Thao tác file mới phải ghi vào đây.
- `Locks.cs`: tìm app đang giữ file khi không đổi tên / xóa được.
- `Reveal.cs`: nhận lệnh "mở thư mục và chọn file" từ app khác. Mở thư mục thường thì ghi trong registry (`Integration.Folders`): lệnh `open` ở `Directory` / `Drive`, lệnh `explore` ở `Folder` (Electron / Chrome dùng cái này).
- `Index.cs`: tìm file. `Thumbs.cs`: thumbnail và kích thước ảnh.

## Test
Chạy sau mỗi lần sửa. Build ra `test-out\bin` để không đụng bản DEV đang mở; `test-out` không đưa lên Git.
- `design/test/make-data.ps1 -Out <thư mục>` tạo dữ liệu thử.
- `MStack.exe --test <file.js>` chạy kịch bản và ghi kết quả ra file `.log` cạnh nó: `app-test.js` (toàn app), `pack-test.js` (nén / giải nén), `undo-test.js` (xóa từ Tree, hoàn tác), `guard-test.js`, `lock-test.js` (file đang bị app khác giữ).
- `search-test.ps1` test tìm kiếm. `install-test.ps1` chỉ chạy trên GitHub.

## Quy tắc giao diện
- Mọi chữ trong app (nút, menu, tooltip, thông báo, báo lỗi, khay hệ thống) viết tiếng Anh, ngắn, dễ hiểu. Chỉ viết tiếng Việt ở mục chủ dự án yêu cầu riêng. Ghi chú trong code và trả lời chủ dự án vẫn bằng tiếng Việt.
- Theo skill `m-skill` nếu có. Nền tối, màu nhấn đỏ `#E5383B`, có cả giao diện sáng. Header chỉ có logo, không có chữ tên app.
- Luôn có "Created by Mondiro" ở một góc.
- Chỉ kiểm tra cập nhật khi người dùng bấm nút; đang là bản mới nhất thì hiện "latest" màu xanh lá. Không có bảng "What's new".
- Không dùng vạch dọc để đánh dấu, không dùng emoji làm icon. Tôn trọng cài đặt giảm chuyển động.
- Phím tắt mới phải thêm vào `KEYS` và tooltip.

## Lưu ý
- Repo public: không ghi thông tin cá nhân, mật khẩu, token.
- WinRAR giữ bản quyền tạo file .rar: app chỉ gọi WinRAR đã cài, máy không có thì mục đó tự ẩn.
- Không ghi hay xóa file của người dùng khi test, chỉ dùng dữ liệu trong `test-out`.
- Chưa thử tay: giải nén .7z trong app, bảng "file đang bị app khác giữ" với Photoshop / Spine thật.
