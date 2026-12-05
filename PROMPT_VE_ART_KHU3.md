# Prompt vẽ art – Khu 3 "Glimmering Depths" (hang tinh thể)

File dành cho AI vẽ. Đọc hết **Quy định chung**, rồi vẽ lần lượt từng mục. Mỗi mục có bảng file cần nộp và một khối **Prompt** tiếng Anh dùng trực tiếp. Vẽ xong mục nào thì lưu PNG đúng thư mục và báo "xong mục N"; **không** chỉnh import / prefab / scene trong Unity.

## Bối cảnh

Game metroidvania 2D pixel art (Unity URP 2D). Khu 3 nằm **sâu hơn dưới vùng đất** (màn 2 "Mossstone Hollows"), tới sau khi thắng boss Rootwraith. Là một hang tinh thể khổng lồ: đá tối, tinh thể hồng tím phát sáng lạnh mọc khắp vách, máy đào cũ bỏ lại. Khu này dạy hai kỹ năng mới: **Spike Bounce** (chém xuống gai/tinh thể để nảy) và **Double Jump**. Quái dùng lại bộ cũ, **không vẽ quái/boss** trong file này. **Không có tiền cảnh** (vật che trước nhân vật).

Tham khảo không khí khu tinh thể của Hollow Knight (không sao chép hình): dễ đọc nhờ **độ sáng tối** chứ không nhờ màu:
- Thân đá (chỗ đứng được) gần đen, ít chi tiết; **mép trên có viền sáng** để thấy chỗ đứng.
- Nền xa **sáng hơn đất, mờ sương, ít tương phản, không bao giờ đen**; càng xa càng nhạt.
- Tinh thể là điểm sáng nhấn, nhưng không phủ kín màn hình.

## Quy định chung

| Mục | Giá trị |
|---|---|
| Tile | **32×32 px, PPU 32** (như tile vùng đất `Assets/Art/Environment/BuriedDepths/Tiles`) |
| Định dạng | PNG nền **trong suốt**, pixel art cạnh cứng, **không khử răng cưa, không blur, không gradient mượt** (mờ dần dùng dithering) |
| Sheet nhiều ô | Mỗi ô nằm **đúng lưới**, không tràn sang ô bên; ô trống trong suốt hoàn toàn |
| Hướng sáng | Từ trên xuống, ánh tinh thể hắt lên từ dưới/bên cạnh |
| Viền ngoài | `#0C0A14` 1 px |
| **Cấm** | Xanh ngọc `#45DCC4` (màu người chơi), ánh sáng cam/vàng, chữ/watermark, quái/nhân vật |
| Nguy hiểm | Phần gây sát thương có **lõi/đỉnh đỏ cam `#EA6547` – đỏ tối `#8F393D`** để phân biệt với tinh thể trang trí (hồng tím); báo thêm bằng hình nhọn |

### Bảng màu

| Vai trò | Màu |
|---|---|
| Thân đá (đất) | `#120F1A`, chi tiết rất mờ `#1C1826` |
| Viền mép trên đá | 1 px `#9A8FB4`, rồi 2 px `#564D70`, 1 px `#2C2640` |
| Nền xa | `#2A2238` → `#46395A`, sương hồng nhạt `#6B4C78` |
| Tinh thể trang trí | Hồng tím `#C77DC0`, sáng `#E9A8E0`, lõi `#FBE3F6`, bóng `#6E3A70` |
| Ánh sáng tinh thể | Lõi `#FBE3F6`, quầng `#D99BD3` (lạnh, không cam) |
| Kim loại máy đào cũ | `#454052`, `#6E6880`, mặt sáng `#C9C2E0` |

## Thứ tự vẽ

1 → 2 → 3 → 4 → 5 → 6.

---

## 1. Bộ tile đá tinh thể

Lưu vào `Assets/Art/Environment/CrystalDepths/Tiles/`. **Cùng bố trí atlas 4×4 với tile vùng đất** để ghép ngay vào cách dựng màn hiện có.

| File | Kích thước | Nội dung |
|---|---|---|
| `Crystal_Terrain_32px.png` | 128×128 (4×4 ô 32×32) | Atlas đủ 16 ô |
| `Tiles32/Crystal_r{hàng}_c{cột}.png` | 32×32 mỗi file (16 file) | Từng ô tách riêng, r/c tính từ trên xuống / trái sang phải |

Bố trí ô (giống `Earth_r*_c*`):

| Hàng | Cột 0 | Cột 1 | Cột 2 | Cột 3 |
|---|---|---|---|---|
| 0 | góc trên-trái | mép trên | góc trên-phải | góc lõm trên-trái |
| 1 | mép trái | ruột | mép phải | góc lõm trên-phải |
| 2 | góc dưới-trái | mép dưới | góc dưới-phải | góc lõm dưới-trái |
| 3 | ruột biến thể 1 | ruột biến thể 2 | ruột biến thể 3 | góc lõm dưới-phải |

- Viền sáng **chỉ ở mặt hướng lên** (mặt đứng được); mép trái/phải/dưới chỉ 1 px `#2C2640`.
- Thân đá tối, đường nứt rất mờ; vài ô mép trên có **tinh thể nhỏ mọc** (≤ 6 px cao, không che mép đứng).
- Góc lõm: ô đá đặc, chỗ góc hở lên trên có đoạn viền sáng nhỏ.
- Mọi ô mép/ruột ghép liền mạch.

**Prompt:**
```
Pixel art 2D platformer terrain tileset, 32x32 px per tile, atlas 128x128 px (4 columns x 4 rows),
every tile exactly on the 32px grid, transparent background, hard pixel edges, no anti-aliasing, no blur.
Setting: a deep crystal cave below an earth region. Readability like Hollow Knight: the rock body is a
near-black silhouette (#120F1A) with very faint cracks (#1C1826), and only the WALKABLE TOP SURFACE has a
bright rim: 1px #9A8FB4, then 2px #564D70, then 1px #2C2640. Left/right/bottom edges only a 1px #2C2640 line.
Some top-edge tiles have tiny glowing pink crystals sprouting (max 6px tall, colors #C77DC0 / #E9A8E0 /
core #FBE3F6) that never cover the standing edge.
Layout, row 0: top-left corner, top edge, top-right corner, inner corner top-left. Row 1: left edge,
center fill, right edge, inner corner top-right. Row 2: bottom-left corner, bottom edge, bottom-right
corner, inner corner bottom-left. Row 3: center variant 1, center variant 2, center variant 3, inner
corner bottom-right. Inner corners: solid rock with a small piece of the bright rim only where the corner
opens upward. All edge and center tiles tile seamlessly. Also export each tile as its own 32x32 PNG.
No teal, no orange light, no text.
```

---

## 2. Ba lớp nền

Lưu vào `Assets/Art/Environment/CrystalDepths/Background/`. Giống bộ vùng đất: ảnh lớn vẽ tay, code đặt parallax.

| File | Kích thước | Nội dung |
|---|---|---|
| `BG_Far.png` | 1774×887 | Hang xa khổng lồ, kín khung (không alpha): vòm đá mờ sương, cụm tinh thể lớn rất xa phát sáng nhạt |
| `BG_Mid.png` | 1672×941, có alpha | Vách hang tầng giữa, cột tinh thể, giàn máy đào cũ đổ nát |
| `BG_Near.png` | 1672×941, có alpha | Vách gần hơn, tối hơn, cụm tinh thể nhỏ, dây cáp máy đào |

Độ sáng: Far sáng nhất (~35%, không đen), Mid ~22%, Near ~12%. Không vẽ mặt đất trông như đứng được ở nền.

**Prompt:**
```
Pixel art parallax background layers for a 2D side-scroller, hard pixel edges, no anti-aliasing, no blur.
Setting: an enormous crystal cave deep underground, cool pink-violet glow, abandoned old mining machines.
Follow Hollow Knight's layer logic: farther = lighter, hazier, lower contrast; never black.
(1) BG_Far 1774x887, fully opaque: huge hazy cavern vault, distant giant crystal clusters softly glowing,
colors #2A2238 to #46395A with pink haze #6B4C78 and faint crystal light #D99BD3.
(2) BG_Mid 1672x941 with transparency: mid cave walls, tall crystal pillars (#C77DC0 / #E9A8E0 dimmed),
a broken mining rig with rails and a drill arm, main value around #2C2440, low contrast.
(3) BG_Near 1672x941 with transparency: closer, darker rock walls (#1C1730) with small crystal clusters and
hanging mining cables, subtle rim light #3A3050.
No ground that looks walkable, no teal, no orange/yellow light, no text, no characters.
```

---

## 3. Bệ đứng

Lưu vào `Assets/Art/Environment/CrystalDepths/Platforms/`. Bệ phải **sáng, nổi khỏi đá**, nhìn là biết đứng được.

| File | Kích thước | Nội dung |
|---|---|---|
| `Platform_Crystal_Solid.png` | 160×40 | Bệ đá đặc lơ lửng (≈ 5 ô): mặt trên phẳng có viền sáng, đáy lởm chởm tinh thể nhỏ |
| `Platform_Crystal_Mine.png` | 160×40 | Bệ đặc dạng giàn máy đào cũ (thép + đá) |
| `OneWay_Crystal.png` | 32×12 | Đoạn bệ một chiều (thanh tinh thể/thép mảnh), lặp ngang liền mạch; mặt đứng ở 8 px tính từ đáy |
| `OneWay_Crystal_capL.png` / `_capR.png` | 8×12 | Hai đầu bệ một chiều |

**Prompt:**
```
Pixel art 2D platformer platforms, 32 pixels per unit, transparent background, hard pixel edges, no
anti-aliasing. They must read clearly against near-black rock and a hazy pink-violet cave background.
(1) Floating solid rock platform 160x40: flat top with a bright rim (#9A8FB4 over #564D70), dark body
#120F1A, jagged underside with small pink crystals (#C77DC0 / #E9A8E0).
(2) Solid platform 160x40 made of an old mining gantry: steel #6E6880 with lit top #C9C2E0, rivets, a
rock chunk wedged in it.
(3) One-way thin platform segment 32x12, tileable left-right: a slim crystal-and-steel beam, top walking
surface 2px #E9A8E0 with 1px highlight #FBE3F6, body #6E6880, open lattice underneath. Plus left and right
end caps 8x12 (bracket + bolt). No teal, no orange, no text.
```

---

## 4. Gai tinh thể (nguy hiểm, nảy được bằng Spike Bounce)

Lưu vào `Assets/Art/Environment/CrystalDepths/Hazards/`. Gai là thứ người chơi sẽ **chém xuống để nảy** → phải rõ hình nhọn và màu nguy hiểm.

| File | Kích thước | Nội dung |
|---|---|---|
| `Spike_Crystal_Ground.png` | 128×32 | Dải gai tinh thể mọc từ sàn (4 ô), lặp ngang liền mạch |
| `Spike_Crystal_Ceiling.png` | 128×32 | Dải gai trần, đầu nhọn xuống, lặp ngang |
| `Spike_Crystal_Wall.png` | 32×128 | Dải gai mọc từ vách (nhọn sang phải), lặp dọc |

Thân tinh thể tím tối `#6E3A70` → `#9C4A8C`, **đỉnh/lõi đỏ cam `#EA6547`**, viền `#0C0A14`.

**Prompt:**
```
Pixel art hazard strips for a 2D platformer, 32 pixels per unit, transparent background, hard pixel
edges, no anti-aliasing. Sharp crystal spikes that hurt the player (the player can also bounce off them by
attacking downward). Shapes must be clearly pointed and dangerous: crystal bodies dark magenta #6E3A70 to
#9C4A8C, the sharp tips and inner cores red-orange #EA6547 with dark red #8F393D, 1px outline #0C0A14.
(1) Ground spike strip 128x32, points up, seamlessly tileable left-right.
(2) Ceiling spike strip 128x32, points down, tileable left-right.
(3) Wall spike strip 32x128, points right, tileable top-to-bottom.
No teal, no orange glow light, no text.
```

---

## 5. Trang trí và đèn tinh thể (sau đất, không va chạm)

Lưu vào `Assets/Art/Environment/CrystalDepths/Decor/`. Tối hơn chỗ đứng, không viền sáng như mép đất (để không bị nhầm là bệ).

| File | Kích thước | Nội dung |
|---|---|---|
| `Crystal_Cluster_0..3.png` | 64×64 | 4 cụm tinh thể gắn vách/sàn (trang trí) |
| `Crystal_Lamp.png` | 32×48, 2 frame xếp ngang (64×48) | Tinh thể phát sáng làm đèn, nhấp nháy nhẹ |
| `Mine_Cart.png` | 64×48 | Xe goòng cũ |
| `Mine_Rail.png` | 32×16 | Đường ray, lặp ngang |
| `Mine_Drill.png` | 128×96 | Máy khoan cũ (điểm mốc phòng) |
| `Light_Shaft_Crystal.png` | 64×256 | Vệt sáng hồng nhạt, mờ dần bằng dithering |

**Prompt:**
```
Pixel art background decoration for a crystal mine cave, 32 pixels per unit, transparent background,
hard pixel edges, no anti-aliasing. These sit BEHIND the playable area: dimmer than walkable surfaces,
no bright top rims. Draw: four crystal clusters 64x64 (pink-violet #C77DC0 / #E9A8E0 / core #FBE3F6,
shadow #6E3A70, some mounted on rock bits #1C1826); a glowing crystal lamp 32x48 in 2 frames side by side
(64x48 sheet) with a soft flicker, glow #D99BD3; an old mine cart 64x48 and a mine rail 32x16 tileable
(steel #454052 / #6E6880); an abandoned drill machine 128x96; a diagonal light shaft 64x256 of pale pink
pixels #D99BD3 fading out with dithering. No teal, no orange/yellow, no red, no text.
```

---

## 6. Vật phẩm kỹ năng

Lưu vào `Assets/Art/Generated/Player/NewSkills/Pickups/`. Mỗi vật phẩm 8 frame lơ lửng xoay nhẹ, xếp ngang.

| File | Kích thước | Nội dung |
|---|---|---|
| `Pickup_SpikeBounce.png` | 256×32 (8 frame 32×32) | Biểu tượng: mũi kiếm chĩa xuống chạm tinh thể, vòng sáng |
| `Pickup_DoubleJump.png` | 256×32 (8 frame 32×32) | Biểu tượng: đôi cánh nhỏ phát sáng |

Vật có lợi dùng **xanh ngọc** (đây là chỗ duy nhất được dùng): `#45DCC4`, sáng `#B8FFF0`, viền `#0C0A14`.

**Prompt:**
```
Pixel art collectible ability icons for a 2D metroidvania, 32x32 px per frame, 8 frames side by side
(256x32 sheet), transparent background, hard pixel edges, no anti-aliasing. Each floats and slowly
rotates/pulses. Beneficial items use teal: #45DCC4 with highlight #B8FFF0, outline #0C0A14.
(1) "Spike Bounce": a small sword pointing down striking a crystal, with a bounce ring of light.
(2) "Double Jump": a pair of small glowing wings.
No text, no red, no orange.
```

---

## Không cần vẽ

Quái, boss (dùng lại bộ cũ), nhân vật, ghế, thợ rèn, cổng chuyển màn, tiền cảnh.

## Khi nộp

Lưu đúng tên + thư mục, báo "xong mục N". Bên dựng game sẽ nhập, ghép thử vào vài phòng, chụp ảnh trong game để chủ project duyệt.
