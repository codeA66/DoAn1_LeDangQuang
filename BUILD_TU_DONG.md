# Build game tự động trên GitHub

Mỗi lần push thay đổi trong `Assets/`, `Packages/` hoặc `ProjectSettings/` lên nhánh `main`, GitHub Actions tự build bản **Windows** bằng GameCI rồi đăng lên trang **Releases** (mục "Shadow Knight (bản mới nhất)"). Workflow: `.github/workflows/build.yml`.

## Tải game về chơi

1. Mở repo trên GitHub → bên phải chọn **Releases** (hoặc vào `https://github.com/codeA66/DoAn1_LeDangQuang/releases/latest`).
2. Tải **ShadowKnight-Windows.zip**, giải nén, chạy **ShadowKnight.exe**.

Trạng thái build xem ở tab **Actions**. Muốn build lại mà không push: Actions → **Build game** → **Run workflow**.

## Cài đặt một lần: 3 secret Unity

Unity cần giấy phép để build trên máy GitHub. Vào repo → **Settings → Secrets and variables → Actions → New repository secret**, tạo 3 secret:

| Tên | Giá trị |
|---|---|
| `UNITY_LICENSE` | Toàn bộ nội dung file giấy phép `Unity_lic.ulf`. Trên Windows: mở `C:\ProgramData\Unity\Unity_lic.ulf` bằng Notepad, chép hết |
| `UNITY_EMAIL` | Email tài khoản Unity |
| `UNITY_PASSWORD` | Mật khẩu tài khoản Unity |

Chưa có file `.ulf`: mở **Unity Hub → Settings → Licenses → Add → Get a free personal license**, file sẽ xuất hiện ở đường dẫn trên.

Secret chỉ GitHub đọc được khi build; không ai xem lại được nội dung, kể cả trong log.

## Ghi chú

- Lần build đầu mất khoảng 30–60 phút (phải nhập toàn bộ asset); các lần sau nhanh hơn nhờ cache thư mục `Library`.
- Repo công khai nên GitHub Actions miễn phí.
- Nếu build báo không tìm thấy image Unity `6000.5.0f1`: GameCI chưa có bản Docker cho phiên bản này. Khi đó đổi sang phiên bản Unity 6 gần nhất có image (xem https://game.ci/docs/docker/versions) bằng cách thêm `unityVersion: <phiên bản>` vào bước Build trong workflow.
- Build ra thư mục `build/StandaloneWindows64` trên máy GitHub, tên file chạy `ShadowKnight.exe`; các scene lấy theo Build Profiles (`MainMenu` đầu tiên).
