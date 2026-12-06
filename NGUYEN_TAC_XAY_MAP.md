# Nguyên tắc xây map – dành cho AI dựng màn

Đọc trước: `AGENTS.md` (màu, quy trình), `HUONG_DAN_BUILD_LEVEL.md` (cách dựng từng bước, thước đo nhân vật, phần "Tự dựng thêm phòng cho Level3"). File này là **nguyên tắc thiết kế**, khớp với HUONG_DAN mục 6.

## 0. Quy tắc cứng

1. **Không tự đoán thiết kế.** Chủ đề, số phòng, quái, cơ chế, độ khó, vị trí vật phẩm… chưa được chủ project nói rõ thì **hỏi**, đưa phương án, chờ duyệt.
2. **Vẽ sơ đồ trước, dựng sau.** Mỗi đợt 8–9 phòng: sơ đồ (ô lưới) + ghi mục đích từng bệ/bẫy/quái → chủ project duyệt → mới dựng. Gửi **ảnh Game View** sau khi dựng.
3. **Cách dựng: một scene lớn nhiều phòng** (như Level1–3): đục đất bằng RuleTile, mỗi phòng là một `Room` (≥ 29 × 16 ô, sát nhau không hở), camera tự trượt giữa phòng. **Không** chia mỗi phòng một scene.
4. **Bệ lơ lửng = prefab** (`Prefabs/Platform/…`, `OneWayPlatform`), không vẽ bệ bằng tile. Tile chỉ cho nền / tường / trần.
5. **Không tiền cảnh** (cột, xích, dây che trước nhân vật) – chủ project chê. **Không tường nền che trời** (`Tilemap_BackDeco`).
6. **Không ánh sáng màu cam**; đèn dùng tông lạnh của màn. Đồ vật / đèn / đạo cụ không cùng tông với đất (AGENTS quy tắc 9).
7. Phòng khóa (`RoomEncounter`) và phòng boss chỉ đặt khi chủ project yêu cầu.
8. Không lưu / đóng / xóa scene có thay đổi chưa lưu của chủ project. Xong mỗi việc: cập nhật `TUTORIAL.md` (nhật ký số tiếp theo), commit **không** có dòng Co-Authored-By của AI, chỉ push khi được bảo.
9. Tham khảo game khác (Hollow Knight…) bằng **video** gameplay / phân tích, không chỉ đọc wiki.

## 1. Hình khối phòng (rút từ video phân tích Hollow Knight)

- **Không dựng hộp rỗng nền phẳng.** Tạo hình bằng đất đá / máy móc: bậc cao thấp, gờ nhô từ tường, trần lúc thấp lúc cao, khối đặc chắn tầm nhìn.
- **Khoảng trống không dẫn tới đâu thì lấp đặc.** Mỗi vùng rỗng phải là đường đi, chỗ đánh, hoặc chỗ giấu thưởng.
- Đường đi chính đọc được bằng hình khối: nhìn là biết đi đâu. Hành lang ngang nối bằng giếng dọc (người chơi xử lý một trục mỗi lúc).
- Mép vào phòng mới có **≥ 3 ô đất an toàn**.

## 2. Mọi bệ phải có việc

Mỗi bệ thuộc ít nhất một vai trò, ghi rõ trong sơ đồ: **dẫn đường · đỡ phần thưởng · chỗ quái đứng · dạy kỹ năng · đường quay về · chỗ né trong trận**.
- Bệ **gắn vào tường / khối / thùng hàng** nếu được; hạn chế bệ lơ lửng giữa trời.
- **Cấm** thang zic-zắc nhiều bệ y hệt nhau chỉ để leo. Muốn leo: gờ gắn tường so le, thùng + giá đỡ, tháp có bậc.
- Bậc thường ≤ 3 ô cao, hố an toàn 4–5 ô (xem thước đo trong HUONG_DAN).

## 3. Bẫy và gai có mục đích

Bẫy + địa hình = **một thử thách có lời giải đọc được**. Vai trò hợp lệ:
- **Dạy**: lần đầu gặp, an toàn, thấy trước.
- **Thử nhịp** trên đường chính (nhẹ).
- **Kết hợp** với quái.
- **Canh phần thưởng**: nhánh phụ dày bẫy hơn đường chính.
- **Điểm nảy Pogo** (chém xuống để nảy, khi đã có Spike Bounce).

**Cấm** đặt cưa / gai trên sàn trống chỉ để nhảy qua. Bẫy luôn **báo trước** (rung, tia mờ, khói) và báo nguy hiểm bằng **hình dạng + đỏ cam**.

## 4. Kỹ năng: dạy rồi thử ngay

Theo GMTK / Hollow Knight: **chặn đường → phòng tập an toàn → bài thử nhỏ → kết hợp → khó**.
- Nhặt kỹ năng xong là **phòng ngay sau dùng nó** (vd nhặt Dash → hố gai đúng tầm Dash).
- Có nhánh / bí mật chỉ mở được bằng kỹ năng sau này (thấy được nhưng chưa với tới).

## 5. Đường tắt, cần gạt, cửa

- **Cần gạt đặt cùng màn hình với cánh cửa nó mở**, ngay cạnh cửa, ở **phía bên kia** (đứng phía bị chặn vẫn thấy cần qua song cửa). Chém cần → cửa mở ngay trước mắt, mở vĩnh viễn.
- Đường tắt mở ra **sau** khi người chơi đã đi đường vòng dài.
- Mỗi màn một kiểu cửa đường tắt nhận ra được, khác với cửa cần kỹ năng.

## 6. Lối ra và điều hướng

- **Lối ra phải nhìn thấy được.** Không giấu cửa đi xuống dưới bệ phải bấm S mới biết; dùng lỗ hở rõ trên sàn, khe trên tường, ánh sáng hắt ra.
- **Mỗi phòng một điểm nhận diện** (cỗ máy, tượng, cây đèn lớn, hình khối lạ) để người chơi nhớ "phòng có cái máy khoan".
- Đặt đèn ở nơi muốn người chơi đi tới: lối ra, gờ cao, bí mật nửa kín nửa hở.
- Phần thưởng **thấy được nhưng chưa với tới** để gợi quay lại.

## 7. Nhịp màn

- Xen kẽ **khó → nghỉ → khó**; không 3 phòng khó liền nhau.
- Phòng nghỉ: không quái, có ghế; trước phòng boss luôn có ghế.
- Phòng đầu một loại quái: chỗ rộng, dễ học pattern. Quái thứ hai đặt chỗ phải vừa leo vừa đánh. Có cảnh quái đi **dưới chân** để dạy chém xuống.
- Quái đã giết trong một phòng không cần hồi khi ra vào liên tục (tránh cày tiền) – hỏi chủ project nếu cần đổi.

## 8. Dễ nhìn (độ sáng tối kiểu Hollow Knight)

- **Thân đất gần đen, ít chi tiết; mép trên (chỗ đứng) có viền sáng.**
- **Nền xa sáng hơn đất, mờ sương, ít tương phản, không bao giờ đen**; càng xa càng nhạt.
- Bệ, cần gạt, vật tương tác **sáng và khác tông** đất.
- Dễ đọc nhờ độ sáng, không nhờ màu. Luôn kiểm tra bằng **ảnh Game View**.

## 9. Checklist mỗi phòng (ghi vào sơ đồ)

- [ ] Phòng này dạy / thử / thưởng **điều gì**?
- [ ] Mọi bệ, bẫy, quái đều có vai trò ghi rõ?
- [ ] Có **điểm nhận diện**?
- [ ] Lối ra nhìn thấy được, mép vào có đất an toàn?
- [ ] Không có khoảng rỗng thừa, không bệ lơ lửng vô cớ, không thang zic-zắc?
- [ ] Đúng nhịp (sau phòng khó có phòng nghỉ)?
- [ ] Đi qua được bằng kỹ năng người chơi **đang có** ở thời điểm đó (đối chiếu thước đo)?
- [ ] Chụp ảnh Game View gửi chủ project duyệt?

## Màn hiện có (tham chiếu)

| Màn | Scene | Ghi chú |
|---|---|---|
| 1-1 / 1-2 Nhà máy | Level1, Level2 | Tím đêm |
| 2-1 Mossstone Hollows (vùng đất) | Level3 | Kết thúc ở R27 boss Rootwraith, thắng mở cổng |
| 3-1 Glimmering Depths (hang tinh thể) | Level4 | Tuyến chính R01–R20, kho bí mật S01, lối bảo trì S02 và đường tắt R15 → R12. Mở **Spike Bounce** ở R02 và **Nhảy đôi** ở R04. Có gai, bệ lật, tia tinh thể, máy ép và bốn loại quái Khu 3. Art ở `PROMPT_VE_ART_KHU3.md`, cấu hình ở `TUTORIAL.md` mục 9g. |
