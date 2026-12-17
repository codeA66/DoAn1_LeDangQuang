# Prompt: đưa cảm giác menu của Foxy (SE116) sang menu Shadow Knight (giao cho AI khác)

Dán toàn bộ phần dưới đây cho AI thực hiện.

---

Bạn làm việc trong project Unity 6000.5.0f1 (URP 2D) tại `D:\DoAn1_LeDangQuang`, game "Shadow Knight". Đọc `AGENTS.md` trước. Trao đổi bằng tiếng Việt, chữ trong game bằng tiếng Anh.

## Nguồn tham khảo: project Godot Foxy (môn SE116), chỉ ĐỌC, không sửa

Thư mục: `C:\Code\UITxVNG\SE116_Nhom5_UITxVNG` (GDScript, Godot 4). Đọc các file sau để hiểu cách làm rồi **viết lại bằng C# cho Unity**. Không copy art/chữ tiếng Việt của Foxy.

| File Foxy | Nội dung cần học |
|---|---|
| `ui/menus/main/widgets/menu_item.gd` | Mục menu: hover = chọn; hạt kim cương trượt vào hai bên + **nét gạch dưới chữ mở rộng từ giữa** (`glow_time` 0.18 s); khi bấm: chữ co lại (press), rồi "tụ" (`IMPACT_PHASE` 0.42) → bật nảy + **vòng mực đứt nét lan ra**, vệt sáng ngang, **tia sáng quét dọc nét gạch dưới**, 12 hạt sáng (`END_PHASE` 1.7). Các mục **không được chọn lùi ra**: thu nhỏ 9 %, mờ 85 %, trượt xa khỏi mục được chọn, mục càng xa càng trễ 0.12 nhịp (`_draw_feedback`, nhánh `_distance != 0`). Ô hồ sơ được chọn có **dải sáng mờ dần về hai đầu + hai nét kẻ trên dưới** (`_draw_band`). |
| `ui/menus/main/screens/home_screen.gd` | Bấm mục → tất cả mục chạy feedback cùng lúc → chờ `confirm_time` 0.32 s → mới chuyển màn. Khi màn hiện, từng mục hiện lần lượt (bắt đầu 0.16, cách 0.095 nhịp) và cả danh sách trượt lên. |
| `ui/menus/main/screens/menu_screen.gd` | Nhịp chung khi hiện màn: lớp tối, tiêu đề fade + trượt nửa `screen_slide`, **nét trang trí mở từ giữa ra** (`reveal` 0.12→0.81), nút Back hiện sau cùng (0.46→1), khung nội dung phóng 0.956→1. **Đảo chiều ngay tại khung đang vẽ** nếu người chơi bấm quay lại giữa chừng. |
| `ui/menus/main/screens/profiles_screen.gd` | Ô hồ sơ hiện lần lượt (trễ 0.23 + 0.3·i/(n−1), mỗi ô 0.47 nhịp), danh sách trượt lên. |
| `ui/menus/main/widgets/ornament_divider.gd` | Nét kẻ mảnh mờ dần hai đầu, kim cương giữa, chạy `reveal` từ giữa ra. |
| `ui/menus/main/widgets/menu_logo.gd` | Logo hiện: chữ fade 1.2 s, nét kẻ mở ra, con dấu "đóng" (scale 1.2→1 sau khi chữ hiện xong). |
| `ui/menus/main/main_menu.gd` | Âm thanh: MOVE mỗi lần đổi focus (pitch ngẫu nhiên 0.94–1.06), CONFIRM/OPTION/TAB (0.96–1.04), BACK; không phát MOVE khi đang vào game. Thoát game: fade đen rồi mới quit. Vào game: nhạc menu giảm dần. |
| `ui/menus/main/main_menu_data.gd` | Nhịp chuẩn: `screen_fade_time` 0.35, `page_reveal_time` 0.48, `screen_slide` 18, `intro_fade_time` 1.6. |

## Hiện trạng Shadow Knight (đã có, KHÔNG làm lại)

`Assets/Scripts/UI/MainMenu.cs` (~1080 dòng, UI dựng bằng code trên canvas 1920×1080) đã có: mũi chọn trượt + "thở" (`UpdatePointers`, `FocusTime` 0.16), co nút khi bấm (`Press`, `PressTime` 0.10), chùm tia sáng `PlayBurst` (`BurstTime` 0.66), chuyển màn fade + trượt (`TransitionTo`, 0.20 / 0.30 s, `ScreenSlide` 14), modal Quit fade + phóng (`AnimateQuit`), intro từ đen + mục hiện lần lượt (`PlayIntro`), fade đen vào game (`FadeIntoLevel`), nền dịch nhẹ + sương + hạt bụi (`AnimateAtmosphere`). Hàm tiện ích: `Animate(duration, apply)` (dùng `Time.unscaledDeltaTime`), `EaseOut`, `Fade`, `SetBlackout`, `SetAnimating`/`InputLocked`.

Đọc kỹ các hàm trên trước khi sửa; mở rộng chúng thay vì viết hệ thứ hai song song.

## Việc cần làm (những gì Foxy có mà Shadow Knight còn thiếu)

1. **Nét gạch dưới chữ** của mục đang chọn mở từ giữa ra theo focus (menu chính, nút Back/Launch).
2. **Mục không được chọn lùi ra khi bấm** (thu nhỏ, mờ, trượt ra xa, trễ theo khoảng cách) và chờ ~0.32 s rồi mới chuyển màn, như `home_screen.gd`. Giữ `PlayBurst` hiện có; bổ sung **vòng sáng đứt nét lan ra** và **tia sáng quét dọc nét gạch dưới** nếu hợp mắt.
3. **Hiện màn theo nhịp chung** cho cả Select Profile / Options / Quit, không chỉ màn chính: tiêu đề trượt nửa khoảng, nét trang trí tiêu đề (`HeaderRule`) mở từ giữa ra (đổi sang co giãn bề ngang hoặc `uvRect`), ô hồ sơ / dòng Options hiện lần lượt, nút Back hiện sau cùng.
4. **Đảo chiều giữa chừng**: bấm Esc/B trong lúc màn đang hiện thì quay lui từ đúng trạng thái đang vẽ, không chờ chạy xong.
5. **Ô hồ sơ đang chọn**: dải sáng mờ hai đầu + hai nét kẻ mảnh trên dưới thay cho nền hộp đặc.
6. **Âm thanh menu**: move / confirm / back với pitch ngẫu nhiên như trên; không phát khi `InputLocked` hoặc đang vào game; âm lượng theo `GameOptions` (Master × Sfx). Project chỉ còn `Assets/Audio/10_UI_Menu_SFX/079_Buy_sell_01.wav`. Foxy có `assets/audio/sfx/system/ui_core/ui_hover.ogg`, `ui_click_confirm.ogg`, `ui_cancel_back.ogg` — **hỏi chủ project** có được chép ba file này sang `Assets/Audio/10_UI_Menu_SFX/` không trước khi chép; chưa được thì để sẵn trường `[SerializeField] AudioClip` và bỏ qua khi null.
7. **Thoát game**: fade đen (~0.35 s) rồi mới `Application.Quit()`.

## Ràng buộc

- Không đổi bố cục, màu (`Ink #F2EEE4`, `Muted #BDB8AE`, `Night`…), font Beholden Book, chữ hiện có. Màu ánh sáng hiệu ứng dùng trắng ngà, không ánh cam (Foxy dùng `LIGHT` vàng cam — **đổi sang Ink**).
- Mọi animation dùng thời gian unscaled; không thêm package tween.
- Bàn phím, chuột, tay cầm, Esc/B, dropdown, đổi phím trong Options phải chạy đúng; chuột không được bấm xuyên khi đang chuyển màn.
- Theo `AGENTS.md`: không tự đoán thiết kế, thiếu thông tin thì hỏi; không lưu scene có thay đổi của người khác.
- Không mở được Unity (máy lag): kiểm tra biên dịch bằng batchmode
  `"D:\Unity Editor\6000.5.0f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath "D:\DoAn1_LeDangQuang" -logFile "D:\DoAn1_LeDangQuang\Logs\batch_compile.log"` (đặt `TEMP`/`TMP` = `D:\UnityTemp`), tìm `error CS`. Xem thật: đóng Unity, chạy `build_windows.bat`, mở `Builds\Windows\ShadowKnight.exe`.
- Xong: thêm dòng nhật ký vào `TUTORIAL.md` (số tiếp theo thực tế), commit thẳng lên `main` bằng tiếng Việt không dấu, **không** thêm dòng Co-Authored-By của AI.

## Báo cáo khi xong

Liệt kê từng mục 1–7: đã làm / bỏ qua (vì sao), thời lượng, hàm đã sửa; nói rõ đã xem bằng build thật hay chỉ biên dịch.
