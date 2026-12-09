# Build game

## Cách 1 – Build trên máy mình (không cần cài đặt gì thêm)

1. **Đóng Unity.**
2. Bấm đúp **`build_windows.bat`** ở thư mục gốc project.
3. Chờ vài phút (Unity chạy nền, không mở cửa sổ). Xong sẽ tự mở thư mục `Builds`:
   - `Builds\Windows\ShadowKnight.exe` – chạy chơi luôn.
   - `Builds\ShadowKnight-Windows.zip` – gửi cho người khác.

Đang mở Unity thì dùng menu **LuHanh → Build → Windows** (ra `Builds\Windows`). Thư mục `Builds/` không đưa lên Git. Log: `Logs\build_windows.log`.

## Cách 2 – Build trên GitHub (artifact)

Workflow `.github/workflows/build.yml` (GameCI) **chỉ chạy khi bấm tay**: tab **Actions → Build game → Run workflow**. Chạy xong, mở lần chạy đó, kéo xuống mục **Artifacts** để tải **ShadowKnight-Windows** (giữ 30 ngày). Không tạo Release.

Cần 3 secret (repo → **Settings → Secrets and variables → Actions → New repository secret**):

| Tên | Giá trị |
|---|---|
| `UNITY_LICENSE` | Toàn bộ nội dung file `C:\ProgramData\Unity\Unity_lic.ulf` |
| `UNITY_EMAIL` | Email tài khoản Unity |
| `UNITY_PASSWORD` | Mật khẩu tài khoản Unity |

**Lưu ý:** Unity Hub mới kích hoạt giấy phép Personal kiểu mới (`%LOCALAPPDATA%\Unity\licenses\UnityEntitlementLicense.xml`), **không** tạo file `.ulf` mà GameCI cần. Thử Unity Hub → Settings → Licenses → Return license → Add → Get a free personal license rồi xem file `.ulf` có xuất hiện không. Nếu không có, dùng Cách 1.

Nếu build báo không có image Unity `6000.5.0f1`, thêm `unityVersion: <bản Unity 6 gần nhất GameCI có>` vào bước Build (danh sách: https://game.ci/docs/docker/versions).
