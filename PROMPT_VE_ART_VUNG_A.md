# Prompt vẽ art môi trường – Vùng A "Forgotten Foundry"

File dành cho AI vẽ. Đọc hết phần **Quy định chung** trước, rồi vẽ lần lượt từng mục theo **Thứ tự vẽ**. Mỗi mục có bảng file cần nộp và một khối **Prompt** (tiếng Anh) để dùng trực tiếp. Vẽ xong mục nào thì lưu PNG đúng thư mục ghi trong mục đó và báo lại; không cần sửa gì trong Unity.

## Mục tiêu

Game là metroidvania 2D pixel art (Unity URP 2D), bối cảnh nhà máy bỏ hoang, đêm, tông tím. Hiện màn chơi **khó nhìn**: đất và nền cùng một độ tím, bệ đứng được không nổi, lối ra không rõ. Toàn bộ art mới phải theo cách Hollow Knight làm cho dễ đọc (rút từ video phân tích art Hollow Knight – Nonsensical 2D, Khaled Draws, Trent Kaniuga – và đo khung hình gameplay):

- Chỗ đứng được (đất, bệ) phải **nhìn ra ngay**: thân đất gần đen, ít chi tiết, **mép trên có viền sáng**.
- Nền xa **sáng hơn đất, mờ sương, ít tương phản, không bao giờ đen**; càng xa càng nhạt.
- Tiền cảnh (vật che trước nhân vật) **đen tuyền**, chỉ ở mép màn hình.
- Dễ đọc nhờ **độ sáng tối**, không nhờ màu sắc.

## Quy định chung (bắt buộc cho mọi file)

| Mục | Giá trị |
|---|---|
| Đơn vị | **32 px = 1 ô** (PPU 32). Kích thước mỗi file đúng như bảng, không tự đổi |
| Định dạng | PNG, nền **trong suốt**, pixel art cạnh cứng, **không khử răng cưa, không blur, không gradient mượt** (mờ dần thì dùng dithering/chấm pixel) |
| Sheet nhiều ô | Mỗi ô nằm **đúng lưới 32×32**, không lệch, không tràn sang ô bên; ô trống phải **trong suốt hoàn toàn** |
| Hướng sáng | Từ trên xuống, hơi lệch trái |
| Viền ngoài | `#0C0A14` 1 px (trừ khi mục ghi khác) |
| **Cấm** | Xanh ngọc `#45DCC4` (màu của người chơi), ánh sáng cam/vàng, đỏ (chỉ dành cho bẫy), chữ/watermark (trừ chữ "FOUNDRY" ở mục 10) |
| Chữ trong game | Tiếng Anh |

### Thang độ sáng (từ xa tới gần)

| Lớp | Độ sáng | Màu chính |
|---|---|---|
| Trời | sáng nhất trong nền, không đen | `#302345` → `#4A3C66` |
| Nhà máy xa | ~30% | `#3A2F52` |
| Nhà máy giữa | ~20% | `#2A2240` |
| Công trình gần | ~12% | `#1C1730` |
| Máy móc trang trí trong phòng (sau đất) | ~15%, nhạt màu | `#241E36`, sáng `#3A3450` |
| **Đất** | thân ~6%, **viền mép trên sáng** | thân `#100D18`, viền `#8A82A6` |
| **Bệ, cửa, cần gạt (đồ dùng được)** | sáng, nổi | `#6E6880`, mặt sáng `#C9C2E0` |
| Tiền cảnh | 0–2% | `#0C0A14` |
| Đèn | lạnh | lõi `#E9E2FF`, quầng `#B9A8F0` |

## Thứ tự vẽ

1 → 2 → 5 → 9 → 7 → 6 → 8 → 4 → 3 → 10 (theo mức ảnh hưởng tới độ dễ nhìn).

---

## 1. Bộ tile đất

Lưu vào `Assets/Art/Generated/Tiles/Foundry/`.

| File | Kích thước | Nội dung |
|---|---|---|
| `Foundry_Ground.png` | 192×128 px (6 cột × 4 hàng ô 32×32) | 22 ô theo bảng dưới, 2 ô cuối trong suốt |
| `Foundry_GroundLip_0.png`, `_1`, `_2` | 32×32 px mỗi file | Viền trang trí đặt chồng lên mép trên, chỉ vẽ ở **4 hàng pixel trên cùng**, còn lại trong suốt, lặp ngang được |

Thứ tự ô:

| Hàng | Cột 1 → 6 |
|---|---|
| 1 | góc trên-trái · mép trên · góc trên-phải · cột đơn – đầu trên · khối đơn 1 ô · mép trên (biến thể 2) |
| 2 | mép trái · ruột · mép phải · cột đơn – thân · ruột (biến thể 2) · ruột (biến thể 3) |
| 3 | góc dưới-trái · mép dưới · góc dưới-phải · cột đơn – đáy · góc trong trên-trái · góc trong trên-phải |
| 4 | hàng ngang đơn – trái · hàng ngang đơn – giữa · hàng ngang đơn – phải · góc trong dưới-trái · góc trong dưới-phải · (trống) |

Lưu ý:
- Đường nối, đinh tán trên thân đất **rất mờ** (`#1A1624` trên `#100D18`); rõ quá sẽ thành lưới kẻ ô lặp lại trong game.
- Viền sáng **chỉ ở mặt hướng lên** (mặt đứng được). Mép trái/phải/dưới chỉ 1 px `#2A2538`.
- Góc trong (góc lõm): ô đất đặc, mấy pixel ở góc hở lên trên phải có đoạn viền sáng nhỏ.
- Các ô mép và ruột ghép liền mạch với nhau.

**Prompt:**
```
Pixel art 2D platformer terrain tileset, 32x32 px per tile, sheet 192x128 px (6 columns x 4 rows),
every tile exactly on the 32px grid, transparent background, hard pixel edges, no anti-aliasing, no blur.
Style reference: Hollow Knight readability — terrain body is a near-black silhouette with very low
detail, and only the WALKABLE TOP SURFACE gets a bright rim, so the player instantly sees where to stand.
Theme: old abandoned industrial foundry (riveted steel plates, buried girders), dark purple night mood.
Colors: body #100D18 with very subtle plate seams and rivets in #1A1624 (keep contrast extremely low).
Top edge of any tile that faces up: 1px bright rim #8A82A6 on the very top row, then 2px #4E4866,
then 1px #2A2538 fading into the body. Left/right/bottom edges: only a 1px #2A2538 line, no bright rim.
Inner corners: solid body tile with a small piece of the bright rim only where the corner opens upward.
Tiles in order, row 1: top-left corner, top edge, top-right corner, single column top, single 1x1
block, top edge variant 2. Row 2: left edge, center fill, right edge, single column middle,
center variant 2, center variant 3. Row 3: bottom-left corner, bottom edge, bottom-right corner,
single column bottom, inner corner top-left, inner corner top-right. Row 4: single horizontal row
left end, row middle, row right end, inner corner bottom-left, inner corner bottom-right, empty
(fully transparent). The last tile of row 4 is also fully transparent.
All edge and center tiles must tile seamlessly with their neighbors. No teal, no orange glow, no text.
Also draw 3 separate 32x32 "lip" decoration tiles to overlay on top surfaces: a thin broken steel
trim with tiny hanging rust drips and 1-2 rivets, top 4px only, colors #8A82A6 / #4E4866 / #2A2538,
transparent elsewhere, each tileable left-right.
```

---

## 2. Bệ một chiều

Lưu vào `Assets/Art/Generated/Props/`. Bệ phải **sáng hơn hẳn đất và khác kiểu**, nhìn là biết "thanh thép đứng được, nhảy xuyên từ dưới lên được".

| File | Kích thước | Nội dung |
|---|---|---|
| `oneway_beam.png` | 32×12 px | Đoạn giữa, lặp ngang liền mạch |
| `oneway_beam_capL.png` | 8×12 px | Đầu trái, giá đỡ + bulông |
| `oneway_beam_capR.png` | 8×12 px | Đầu phải (đối xứng) |

Mặt đứng được nằm ở **8 px tính từ đáy** (pivot giữa ngang, cách đáy 8 px).

**Prompt:**
```
Pixel art 2D platformer asset, 32 pixels per unit, transparent background, hard pixel edges,
no anti-aliasing. A thin one-way steel catwalk platform that the player can jump up through.
Must read clearly against near-black terrain and a dark purple background, like platforms in
Hollow Knight: bright, flat, obvious standing surface on top, lighter structure below.
Middle segment 32x12 px, seamlessly tileable left-right: top walking surface 2px light #C9C2E0
with occasional 1px highlight #ECE8F8, a steel beam body #6E6880 3px, below it a small open
truss/lattice in #454052 with gaps showing the background, 1px outline #0C0A14.
Left end cap 8x12 px and right end cap 8x12 px (mirror): a bracket with one bolt, same colors.
Old foundry style, slightly worn. No teal, no orange glow, no text.
```

---

## 3. Cửa đường tắt, cần gạt, mép lỗ đi xuống

Lưu vào `Assets/Art/Generated/Props/`. Một kiểu thống nhất cho cả vùng (như Hollow Knight: mỗi vùng một kiểu cửa đường tắt dễ nhận ra). Cần gạt được **chém** để mở, đặt cạnh cửa.

| File | Kích thước | Nội dung |
|---|---|---|
| `foundry_gate_bars.png` | 32×32 | Đoạn song sắt cửa đứng, lặp dọc |
| `foundry_gate_capTop.png` / `foundry_gate_capBottom.png` | 32×16 | Vòm nhỏ có khóa / chân cửa |
| `foundry_hatch.png` | 32×16 | Đoạn cửa sập ngang (lưới sắt trên sàn), lặp ngang |
| `foundry_hatch_capL.png` / `foundry_hatch_capR.png` | 8×16 | Bản lề hai đầu |
| `foundry_lever_base.png` | 24×12 | Đế cần, pivot giữa đáy |
| `foundry_lever_handle.png` | 8×32, 2 frame | Frame 1 dựng đứng, núm phát sáng (chờ chém); frame 2 nghiêng 45°, tắt sáng (đã gạt) |
| `foundry_drop_edge_L.png` / `foundry_drop_edge_R.png` | 32×32 | Mép lỗ đi xuống: sàn gãy + xích treo + dải sọc báo |

**Prompt:**
```
Pixel art 2D platformer props, 32 pixels per unit, transparent background, hard pixel edges,
no anti-aliasing, no blur. A consistent "shortcut gate" visual family for an abandoned industrial
foundry area, inspired by how Hollow Knight gives each area one recognizable lever-gate style.
Colors: steel #6E6880, lit faces #C9C2E0, dark structure #454052, outline #0C0A14.
1) Vertical gate bar segment 32x32 px, tileable top-to-bottom: 3 thick vertical iron bars with
   rivets and one horizontal brace, gaps transparent.
2) Gate top cap 32x16 px: small riveted arch with a padlock-like gear emblem; gate bottom cap
   32x16 px: heavy foot plate.
3) Horizontal floor hatch segment 32x16 px, tileable left-right: a riveted iron grate with
   transparent gaps; plus left and right hinge caps 8x16 px.
4) Lever base 24x12 px (pivot bottom center) and lever handle 8x32 px in 2 frames:
   frame 1 upright with a softly glowing knob in pale violet #D9CCFF and a 1px ring of light dots
   (meaning "hit me"), frame 2 tilted 45 degrees with the knob unlit #6E6880 (already pulled).
5) Drop-hole floor edge tiles, left and right, 32x32 px: broken steel floor edge with a short
   hanging chain and a 2px warning stripe pattern #8A82A6 / #2A2538 along the edge, so players see
   "you can drop down here".
No teal, no orange/yellow glow, no red, no text.
```

---

## 4. Dải sương sát mặt đất

Lưu vào `Assets/Art/Generated/Background/Foundry/`. Sương nhạt, sáng nhẹ, dày nhất sát đất để đất tối nổi lên.

| File | Kích thước | Nội dung |
|---|---|---|
| `fog_floor_0.png`, `_1`, `_2` | 256×64 | 3 biến thể, lặp ngang; đáy dày, mờ dần lên bằng dithering |

**Prompt:**
```
Pixel art fog strip for a 2D side-scroller background, 256x64 px, transparent background,
seamlessly tileable left-right, hard pixels, NO smooth gradients and NO blur — fade using
ordered dithering / pixel clusters only. Desaturated pale lavender mist, densest at the bottom
edge (#8F86A8, about 60% opaque), thinning upward through #5C5478 to fully transparent at about
two thirds of the height, with soft rolling wisp shapes along the top of the dense part.
Make 3 variations with different wisp shapes. Purpose: a low ground-fog band behind the play
area so near-black terrain silhouettes stand out, as in Hollow Knight. No text, no other colors.
```

---

## 5. Bốn lớp nền xa (parallax)

Lưu vào `Assets/Art/Generated/Background/Foundry/`. Thay nền rừng/núi hiện tại bằng nhà máy. Lớp xa/giữa/gần: **trong suốt phía trên đường chân trời, đáy chạm mép dưới ảnh, lặp ngang liền mạch**.

| File | Kích thước | Nội dung |
|---|---|---|
| `foundry_sky.png` | 640×384 | Trời đêm tím, mây mỏng, trăng mờ, sáng dần xuống chân trời (không cần lặp) |
| `foundry_far.png` | 512×256 | Bóng ống khói, tháp làm mát rất xa, mờ sương |
| `foundry_mid.png` | 512×256 | Xưởng lớn, cần cẩu, giàn thép, cửa sổ vỡ lấp lánh nhạt |
| `foundry_near.png` | 512×256 | Bồn chứa, ống lớn, tường gạch có vòm, tối hơn |

**Prompt:**
```
Pixel art parallax background layers for a 2D side-scrolling game, 32 pixels per unit,
hard pixel edges, no anti-aliasing, no blur. Setting: a vast abandoned industrial foundry
at night, dark purple palette. Follow Hollow Knight's layer logic: the farther the layer,
the lighter, hazier and lower-contrast it is; the far background never goes to black.
(1) Sky, 640x384, not tiling: night sky gradient (dithered) from #302345 at top to #4A3C66 near
the horizon, a few thin cloud bands, a pale hazy moon, sparse small stars.
(2) Far layer, 512x256, seamlessly tileable left-right, transparent above the skyline:
silhouettes of distant smokestacks, cooling towers and factory roofs in one flat haze color
#3A2F52 with very faint lighter edges #4A3C66, almost no detail.
(3) Mid layer, 512x256, tileable left-right, transparent above: large factory halls, gantry
cranes, steel trusses, a few broken windows with dim cool-violet glints #5C5478; main color
#2A2240, low contrast.
(4) Near background layer, 512x256, tileable left-right, transparent above: storage tanks,
huge pipes, brick walls with arches, darker #1C1730 with subtle rim light #2E2746 on top edges.
Every layer must reach the bottom edge of its image. No teal, no orange or yellow light,
no red, no text.
```

---

## 6. Máy móc trang trí trong phòng (sau đất, không đứng được)

Lưu vào `Assets/Art/Generated/Props/Foundry/`. Phải **tối và nhạt hơn đất**, không có viền sáng, để không bị nhầm là chỗ đứng.

| File | Kích thước | Nội dung |
|---|---|---|
| `mg_pipe_h.png` / `mg_pipe_v.png` | 32×16 / 16×32 | Ống lặp ngang / dọc |
| `mg_pipe_elbow.png` | 16×16 | Cút ống |
| `mg_pipe_valve.png` | 32×32 | Van tay quay |
| `mg_panel_0.png`, `_1`, `_2` | 64×64 | Tấm máy gắn tường: đồng hồ áp suất, công tắc, lỗ thông gió |
| `mg_gear_big.png` | 96×96 | Bánh răng lớn, đặt giữa ảnh (code tự xoay) |
| `mg_girder_v.png` / `mg_girder_h.png` | 32×32 | Dầm chữ I, lặp |
| `mg_window_0.png`, `_1` | 64×96 | Cửa sổ xưởng vỡ, khung sắt, lỗ kính trong suốt |
| `mg_chain_hook.png` | 16×64 | Xích treo móc cẩu |
| `mg_furnace.png` | 128×96 | Lò đúc nguội, miệng lò tối |

**Prompt:**
```
Pixel art background decoration props for an abandoned industrial foundry, 32 pixels per unit,
transparent background, hard pixel edges, no anti-aliasing, no blur. These sit BEHIND the
playable terrain, so they must be dark and desaturated, darker than the walkable surfaces and
clearly not standable: main color #241E36, highlights #3A3450, outline #0C0A14, no bright rims.
Draw: horizontal pipe 32x16 and vertical pipe 16x32 (both tileable), a pipe elbow 16x16, a pipe
valve wheel 32x32; three wall machine panels 64x64 (pressure gauge, lever switches, vent grille);
a large wall gear 96x96 centered (will be rotated in code); vertical and horizontal I-beam girder
segments 32x32 (tileable); two broken factory windows 64x96 with iron frames and transparent
glass holes; a hanging crane chain with hook 16x64; a cold casting furnace 128x96 with a dark
furnace mouth. Old, rusty, riveted. No teal, no orange/yellow glow, no red, no text.
```

---

## 7. Tiền cảnh che mép màn (đen tuyền)

Lưu vào `Assets/Art/Generated/Props/Foundry/`. Vẽ trước nhân vật, ở mép màn hình; chỉ có hình bóng, không chi tiết bên trong.

| File | Kích thước | Nội dung |
|---|---|---|
| `fg_pillar_0.png`, `_1` | 64×256 | Cột thép / gạch đứng, mép bị gặm |
| `fg_chain_long.png` | 24×192 | Xích dài thả từ trên |
| `fg_pipe_bundle.png` | 192×64 | Bó ống ngang ở mép dưới |
| `fg_debris_0.png`, `_1`, `_2` | 96×48 | Đống sắt vụn, dầm gãy |
| `fg_hanging_cables.png` | 128×96 | Dây điện võng từ trần |

**Prompt:**
```
Pixel art foreground silhouettes for a 2D side-scroller, 32 pixels per unit, transparent
background, hard pixel edges, no anti-aliasing, no blur. These pass IN FRONT of the player near
the screen edges, so they are pure near-black silhouettes like Hollow Knight's foreground:
fill #0C0A14, at most a 1px very dark rim #16121F, no interior detail, no highlights.
Draw: two tall industrial pillars 64x256 (riveted steel / broken brick, gnawed edges), a long
hanging chain 24x192, a horizontal pipe bundle 192x64, three scrap-metal debris piles 96x48
(broken girders, gears), and sagging hanging cables 128x96. Readable outer silhouettes only.
No other colors, no text.
```

---

## 8. Đèn (tông tím lạnh, không cam)

Lưu vào `Assets/Art/Generated/Props/Foundry/`.

| File | Kích thước | Nội dung |
|---|---|---|
| `lamp_cage_wall.png` | 16×24, 2 frame | Đèn lồng sắt gắn tường, nhấp nháy nhẹ |
| `lamp_hanging.png` | 16×48, 2 frame | Đèn treo dây |
| `lamp_floor_post.png` | 16×64 | Cột đèn đứng |
| `lightshaft_0.png`, `_1` | 64×256 | Vệt sáng xiên từ cửa sổ/trần, mờ dần bằng dithering |

**Prompt:**
```
Pixel art light props for an abandoned foundry at night, 32 pixels per unit, transparent
background, hard pixel edges, no anti-aliasing. COOL light only: bulb core #E9E2FF, glow pixels
#B9A8F0, metal housing #454052 and #292734, outline #0C0A14. Draw: a wall-mounted iron cage lamp
16x24 in 2 frames (bright / slightly dimmer flicker), a hanging lamp on a wire 16x48 in 2 frames,
a standing lamp post 16x64, and two diagonal light shafts 64x256 made of pale violet #B9A8F0
pixels that fade out with dithering (no smooth gradient) toward the bottom. No orange, no yellow,
no teal, no red, no text.
```

---

## 9. Khung lối ra giữa các phòng

Lưu vào `Assets/Art/Generated/Props/Foundry/`. Lối sang phòng khác phải nhìn ra ngay. Lỗ cửa hông cao 4 ô, lỗ trên sàn/trần rộng 4 ô.

| File | Kích thước | Nội dung |
|---|---|---|
| `door_frame_side.png` | 64×160 | Khung cửa hông (code lật cho bên kia): dầm thép quanh lỗ cao 4 ô, lỗ trong suốt |
| `door_frame_floor.png` | 160×64 | Khung lỗ sàn/trần: mép sắt gãy, xích treo |
| `door_glow_side.png` | 32×128 | Dải sáng tím nhạt mờ dần, đặt trong lỗ cửa hông |

**Prompt:**
```
Pixel art doorway frames marking room exits in a 2D metroidvania, 32 pixels per unit,
transparent background, hard pixel edges, no anti-aliasing. Must make exits obvious at a glance,
like Hollow Knight. (1) Side doorway frame 64x160: steel girders and rivets framing a 4-tile-tall
opening, frame color #454052 with lit edge #8A82A6, the opening itself transparent.
(2) Floor/ceiling opening frame 160x64: a broken steel floor edge around a 4-tile-wide hole with
two short hanging chains, same colors. (3) A soft exit glow strip 32x128 in pale violet #B9A8F0
fading to transparent with dithering, to sit inside side doorways. No teal, no orange, no red, no text.
```

---

## 10. Điểm mốc từng phòng (set piece lớn)

Lưu vào `Assets/Art/Generated/Props/Foundry/`. Mỗi phòng một hình dễ nhớ để người chơi định hướng. Thuộc lớp trang trí sau đất (tối, nhạt) nhưng hình bóng mạnh.

| File | Kích thước | Phòng | Nội dung |
|---|---|---|---|
| `lm_gate_sign.png` | 192×128 | A01 | Cổng nhà máy gãy, biển sắt rỉ chữ "FOUNDRY" |
| `lm_dash_shrine.png` | 160×128 | A05 | Mái vòm điện thờ bằng sắt sau bệ kỹ năng |
| `lm_hub_tower.png` | 128×288 | A12 | Mặt trước tháp điều khiển, bảng máy, đèn nhỏ |
| `lm_crane.png` | 256×160 | A07 | Cần cẩu lớn trên cầu thép |
| `lm_vat.png` | 192×160 | A13 | Nồi đúc lớn nghiêng, kim loại nguội |
| `lm_arena_gate.png` | 256×192 | A23 | Cổng đấu trường boss, vòm đinh tán |

**Prompt:**
```
Pixel art landmark set pieces for rooms of an abandoned industrial foundry, 32 pixels per unit,
transparent background, hard pixel edges, no anti-aliasing. Background props behind gameplay,
dark and desaturated (#241E36, highlights #3A3450, a few accents #8A82A6, outline #0C0A14) but each
with a strong, memorable silhouette. Draw: (1) a broken factory entrance gate 192x128 with a rusty
iron sign reading "FOUNDRY"; (2) an iron shrine dome 160x128 that frames a pedestal; (3) the front
face of a control tower 128x288 with panels and small cool-violet lamps #B9A8F0; (4) a huge gantry
crane 256x160; (5) a giant tilted casting vat 192x160 with cold metal; (6) a boss arena gate
256x192 with ornate riveted arches. No teal, no orange/yellow glow, no red, no text other than
"FOUNDRY".
```

---

## Không cần vẽ lại

Nhân vật, quái, boss, bẫy (cưa, laser, búa, hơi, sàn sập), ghế, trạm di chuyển nhanh, vật phẩm kỹ năng, mảnh bản đồ.

## Khi nộp

Mỗi mục xong: lưu đúng tên file + thư mục, rồi báo "xong mục N". Không chỉnh import/prefab/scene trong Unity; bên dựng game sẽ nhập, ghép thử vào vài phòng, chụp ảnh trong game để chủ project duyệt.
