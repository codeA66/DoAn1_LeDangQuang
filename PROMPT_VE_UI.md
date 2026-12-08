# Prompt vẽ art UI – kiểu Hollow Knight

File dành cho AI vẽ. Vẽ lần lượt từng mục, lưu PNG đúng thư mục `Assets/Art/Generated/UI/HK/`, báo "xong mục N". **Không** chỉnh import / prefab / scene / code.

## Vì sao làm lại

UI hiện tại trông rẻ: mặt nạ máu là khuôn mặt tròn kiểu hoạt hình, hoa văn là dải trắng mảnh, chữ đặt trần không khung. Hollow Knight trông "sang" nhờ (rút từ video gameplay, đo khung hình):
- **Đơn sắc**: trắng ngà trên đen; màu chỉ nằm ở icon vật phẩm.
- **Một bộ hoa văn vẽ tay** (đường dây leo + huy hiệu ở giữa, đối xứng) dùng cho **mọi** bề mặt: thẻ tên khu, khung thoại, chữ nhắc, cửa hàng, menu.
- **Không hộp, không bevel**: chữ nổi trên nền đen trong suốt mờ hoặc trực tiếp trên cảnh.
- HUD nhỏ, thưa, góc trên trái.

## Quy định chung

| Mục | Giá trị |
|---|---|
| Định dạng | PNG nền **trong suốt**, nét vẽ tay mảnh như mực, **cạnh sạch** (đây là UI độ phân giải cao, **không** pixel art) |
| Màu | Trắng ngà `#F2EEE4`, xám nhạt `#BDB8AE`, đen viền `#0C0A14`; bóng mềm đen 40% nếu cần. **Không** màu khác trừ mục ghi rõ |
| Phong cách | Hoa văn dây leo gothic cổ điển + huy hiệu côn trùng / la bàn / mặt nạ nhỏ ở giữa (thế giới riêng của game: lữ khách bí ẩn, nhà máy cũ và hang sâu). **Không sao chép** hình gốc Hollow Knight |
| Đối xứng | Mọi hoa văn đối xứng trái–phải quanh tâm |
| Font chữ trong game | Beholden (đã có) – **không** vẽ chữ vào ảnh |

## 1. Mặt nạ máu (HUD)

| File | Kích thước | Nội dung |
|---|---|---|
| `mask_full.png` | 96×112 | Mặt nạ sứ trắng ngà, hai lỗ mắt đen hình hạt dài, hai sừng nhỏ, viền đen 3 px, bóng nhẹ một bên |
| `mask_empty.png` | 96×112 | Cùng hình, chỉ còn viền mờ, ruột xanh đen trong suốt 35% |
| `mask_crack_0..2.png` | 96×112 | 3 khung nứt dần (cho hiệu ứng vỡ) |
| `mask_shard_0..5.png` | 24×24 | 6 mảnh vỡ trắng ngà |
| `mask_shine.png` | 96×112 | Vệt sáng chéo (lướt qua mặt nạ, cộng sáng) |

**Prompt:** `Hand-drawn game UI icon, transparent background, clean inked lines. A small porcelain mask, cream white #F2EEE4, two long dark almond eye holes, two short horns, 3px black outline #0C0A14, subtle soft shading on one side, elegant and minimal like a premium hand-drawn metroidvania HUD. Variants: full; empty (only a faint outline with a translucent dark navy interior at 35% opacity); three progressively cracked frames; six small broken shards 24x24; a diagonal shine streak overlay. No text, no other colors.`

## 2. Bình Focus (HUD)

| File | Kích thước | Nội dung |
|---|---|---|
| `vessel_frame.png` | 192×192 | Khung bình tròn bằng thủy tinh/kim loại tối, viền trắng ngà vẽ tay, một **sừng cong vút** mọc từ trên-trái rồi kéo dài sang phải (đường dẫn tới hàng mặt nạ) |
| `vessel_back.png` | 160×160 | Lòng bình tối trong suốt |
| `vessel_fill.png` | 160×160 | Chất lỏng trắng ngà phát sáng (đổ đầy hình tròn) |
| `vessel_wave_0..3.png` | 160×24 | 4 khung mặt sóng chất lỏng, lặp ngang |
| `vessel_glow.png` | 224×224 | Quầng sáng khi đầy (mềm, trắng) |

**Prompt:** `Hand-drawn game HUD element, transparent background. A round glass soul vessel 192x192: dark translucent interior, cream white #F2EEE4 inked rim with fine filigree, and a single elegant curved horn sweeping from its top-left and trailing to the right as a thin flourish line. Separate layers: dark interior 160x160; glowing cream liquid fill 160x160; four looping liquid surface wave strips 160x24; a soft white glow 224x224. Minimal, premium, no text.`

## 3. Biểu tượng Shards (HUD)

| File | Kích thước | Nội dung |
|---|---|---|
| `shards_icon.png` | 64×64 | Cụm mảnh tinh thể nhỏ xám trắng ánh xanh nhạt `#C9D6D3` |

**Prompt:** `Hand-drawn currency icon 64x64, transparent background: a small cluster of pale grey-teal crystal shards (#C9D6D3 with white highlights), inked outline, minimal and elegant. No text.`

## 4. Bộ hoa văn dùng chung

| File | Kích thước | Dùng cho |
|---|---|---|
| `orn_title_top.png` | 900×180 | Thẻ tên khu: huy hiệu lớn ở giữa + dây leo hai bên (trên tên) |
| `orn_title_bottom.png` | 600×110 | Thẻ tên khu: dây leo cuộn + mặt dây treo (dưới phụ đề) |
| `orn_dialog_top.png` | 1100×90 | Khung thoại: dây leo dài + huy hiệu nhỏ giữa |
| `orn_dialog_bottom.png` | 700×60 | Khung thoại: dây leo ngắn, chừa chỗ giữa cho mũi tiếp tục |
| `orn_continue.png` | 48×48, 4 khung xếp ngang (192×48) | Mũi chỉ "tiếp tục" hình chữ V / trái tim nhỏ, nhịp đập |
| `orn_prompt_top.png` | 220×40 | Chữ nhắc "Rest / Talk": dây leo nhỏ phía trên |
| `orn_prompt_bottom.png` | 220×56 | Dây leo nhỏ phía dưới, đuôi là **mũi nhọn chỉ xuống** vật |
| `orn_divider.png` | 800×40 | Đường kẻ ngăn tiêu đề trong menu / bảng |
| `orn_pointer_left.png` / `orn_pointer_right.png` | 64×48 | Mũi hoa văn hai bên mục đang chọn trong menu |
| `orn_corner.png` | 128×128 | Góc khung (code xoay 4 góc) cho bảng nâng cấp / cài đặt |
| `orn_save_spin.png` | 64×64, 8 khung (512×64) | Huy hiệu nhỏ xoay khi lưu game |

**Prompt:** `A matching set of hand-drawn ornamental UI flourishes for a premium dark-fantasy metroidvania, transparent background, cream white #F2EEE4 thin inked lines with slight weight variation, perfectly left-right symmetric, gothic vine scrollwork centred on a small emblem (a mysterious traveler's mask / compass motif, original design). Pieces: large title crest with vines 900x180; title underline scroll with a hanging pendant 600x110; long dialogue top border with a small central emblem 1100x90; shorter dialogue bottom border with an empty centre 700x60; a small pulsing V/heart continue marker 4 frames 192x48; tiny prompt flourish top 220x40; prompt flourish bottom ending in a downward pointing tip 220x56; a menu divider line 800x40; left and right menu selection pointers 64x48; a panel corner piece 128x128; a small save emblem spinning 8 frames 512x64. No text, no colors other than cream white and light grey.`

## 5. Khung cửa hàng / nâng cấp

| File | Kích thước | Nội dung |
|---|---|---|
| `panel_shop.png` | 960×760, 9-slice (viền 96 px) | Khung bảng đen đục, viền dây leo, huy hiệu thợ rèn (cái đe) giữa cạnh trên, huy hiệu nhỏ giữa cạnh dưới, góc cuộn |
| `shop_select_rule.png` | 520×24 | Hai đường kẻ mảnh + mũi chevron nhỏ, đánh dấu dòng đang chọn |

**Prompt:** `Hand-drawn shop panel frame 960x760 for 9-slice (96px borders), opaque near-black interior #0C0A14, cream white #F2EEE4 inked vine border with scrolled corners, an anvil emblem at top-centre and a small emblem at bottom-centre. Plus a selection marker 520x24: thin horizontal rule with tiny fleur chevrons. No text.`

## 6. Menu chính

| File | Kích thước | Nội dung |
|---|---|---|
| `menu_logo_frame.png` | 1200×420 | Khung hoa văn quanh logo (chữ logo do code ghi bằng font): dây leo trên + dưới, mặt dây treo giữa |
| `menu_rays.png` | 1920×1080 | Nền: tia sáng tím xanh đậm chiếu chéo trên nền gần đen, rất tối |

**Prompt:** `Hand-drawn ornamental frame around a game logo area 1200x420, transparent, cream white vine scrollwork above and below with a central hanging pendant crest. And a 1920x1080 menu background: very dark near-black with soft deep blue-violet light rays falling diagonally, subtle, painterly. No text.`
