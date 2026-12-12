# Prompt: hiệu ứng và animation cho menu chính (giao cho AI khác)

Dán toàn bộ phần dưới đây cho AI thực hiện.

---

Bạn làm việc trong project Unity 6000.5.0f1 (URP 2D) tại `D:\DoAn1_LeDangQuang`, game metroidvania "Shadow Knight". Đọc `AGENTS.md` trước. Trao đổi bằng tiếng Việt, chữ trong game bằng tiếng Anh.

## Mục tiêu

Menu chính hiện **đứng im hoàn toàn**: chọn/bấm nút không có phản hồi, chuyển giữa các màn hình menu (Main → Select Profile → Options → Quit) bật tắt tức thì, vào game không có chuyển cảnh. Hãy thêm hiệu ứng và animation theo cảm giác menu **Hollow Knight** (xem video gameplay menu Hollow Knight trên YouTube để tham khảo nhịp độ, không sao chép art): tinh tế, chậm, đơn sắc trắng ngà trên nền tối, không nảy bật kiểu game mobile.

## Code hiện có (đọc kỹ trước khi sửa)

- `Assets/Scripts/UI/MainMenu.cs` (~700 dòng): toàn bộ UI dựng bằng code lúc `Awake()` trên canvas tham chiếu 1920×1080 (`UIBuild.SetupOverlay`, `CanvasScaler` Expand). Scene `Assets/Scenes/MainMenu.unity` chỉ gán các trường `[SerializeField]` (font, backdrop, logoFrame, divider, leftPointerArt, rightPointerArt, panelCorner, saveStrip…).
  - `Show(name, dim)`: hủy màn cũ bằng `Retire()` (SetActive false + Destroy) rồi tạo `current` mới có sẵn `CanvasGroup`. **Đây là chỗ thêm fade/slide khi chuyển màn.**
  - `ShowMain()`, `ShowProfiles()`, `ShowOptions()`, `ShowQuit()`/`CloseQuit()` (modal).
  - `Nav(...)` tạo mục chữ của menu chính; `navLabels` + `UpdatePointers()` (chạy trong `LateUpdate`) đặt hai mũi chọn hai bên mục đang chọn và đổi màu chữ `Ink`/`Muted`.
  - `BoxButton(...)`, `Action(...)`: nút ô profile, nút Launch/Back.
  - `LaunchProfile()` → `PlaySaveAnimation()` → `LoadProfileScene()` gọi `SceneManager.LoadSceneAsync` thẳng, chưa có fade ra đen.
- Màu: `Ink #F2EEE4`, `Muted #BDB8AE`, `Panel #121116`, `Selected #2A2824`. Font Beholden Book trong `Assets/Art/Fonts`.
- `Assets/Scripts/UI/PauseMenu.cs`: menu tạm dừng cùng phong cách, có thể áp dụng lại cùng hiệu ứng chọn mục nếu gọn.
- Âm thanh UI: `Assets/Audio/10_UI_Menu_SFX/` hiện chỉ còn `079_Buy_sell_01.wav`. Nếu cần âm chọn/bấm/quay lại, **hỏi chủ project** dùng file nào trước, không tự tải về.

## Việc cần làm

1. **Phản hồi khi chọn mục** (chuột hover hoặc phím/tay cầm di chuyển):
   - Mũi chọn trượt/fade vào vị trí mới (~0.12–0.18 s, ease-out) thay vì nhảy tức thì; thêm chuyển động "thở" nhẹ qua lại vài pixel khi đứng yên.
   - Chữ mục được chọn chuyển màu `Muted → Ink` mượt, có thể phóng nhẹ ~1.04.
2. **Phản hồi khi bấm**: mục nhấp sáng/co nhẹ (~0.1 s) trước khi chuyển màn; chặn bấm lặp trong lúc đang chuyển.
3. **Chuyển giữa các màn menu**: màn cũ fade ra (~0.2 s), màn mới fade vào (~0.3 s) kèm trượt nhẹ 10–20 px; lớp `shade` cũng fade thay vì bật/tắt. Modal Quit fade + co từ 0.96 lên 1.
4. **Mở game**: lần đầu vào menu, fade từ đen; logo/khung hoa văn hiện trước, các mục menu hiện lần lượt sau.
5. **Vào game**: khi Launch Profile, fade toàn màn sang đen rồi mới `LoadSceneAsync` (khớp với chuyển cảnh `SceneTransition` trong game, không để giật hình).
6. **Không khí nền** (nếu còn thời gian): vài hạt bụi sáng mờ trôi chậm, nền dịch rất nhẹ (parallax/breathing). Màu hạt trắng ngà hoặc xanh ngọc nhạt `#B8FFF0`, độ mờ thấp; không dùng ánh cam.

## Ràng buộc

- Mọi animation dùng `Time.unscaledDeltaTime` / coroutine `WaitForSecondsRealtime` (game có thể đang `timeScale = 0`). Không thêm package tween mới (DOTween…) trừ khi chủ project đồng ý; viết coroutine/lerp đơn giản.
- Giữ cấu trúc dựng-bằng-code hiện tại; không chuyển sang prefab/Animator. Không đổi bố cục, màu, chữ đã có.
- Điều khiển bằng bàn phím, chuột và tay cầm phải vẫn chạy đúng (`EventSystem`, Esc/B để quay lại, đổi phím trong Options, dropdown).
- Đúng quy tắc AGENTS.md: không tự đoán thiết kế, thiếu thông tin thì hỏi; không lưu scene có thay đổi của người khác.
- Không mở được Unity (máy lag): kiểm tra biên dịch bằng batchmode
  `"D:\Unity Editor\6000.5.0f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath "D:\DoAn1_LeDangQuang" -logFile "D:\DoAn1_LeDangQuang\Logs\batch_compile.log"` (đặt `TEMP`/`TMP` = `D:\UnityTemp`), tìm `error CS` trong log. Muốn xem kết quả thật: đóng Unity, chạy `build_windows.bat`, mở `Builds\Windows\ShadowKnight.exe`.
- Xong: thêm dòng nhật ký vào `TUTORIAL.md` (số tiếp theo thực tế), commit thẳng lên `main` bằng tiếng Việt không dấu, **không** thêm dòng Co-Authored-By của AI, chỉ push khi chủ project bảo.

## Báo cáo khi xong

Liệt kê từng hiệu ứng đã thêm, thời lượng, file/hàm đã sửa; nói rõ đã kiểm tra bằng build thật hay chỉ biên dịch.
